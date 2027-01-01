// Draws every map the server uses with the game's own graphics, for the map viewer's "Game graphics" option.
//
// The pictures come from the Dark Ages client installed on this computer (seo.dat and ia.dat). They're made locally and
// saved only in Tools/MapViewer/out, which isn't committed: the art belongs to the game, and the repository is public.
// Maps that haven't changed since their picture was made are skipped, so later runs are quick.
//
//     dotnet run --project Tools/MapViewer/MapRenderer -c Release -- "C:\KRU\Dark Ages"

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using DALib.Data;
using DALib.Drawing;
using SkiaSharp;

var client = args.Length > 0 ? args[0] : @"C:\KRU\Dark Ages";
var repo = FindRepo(AppContext.BaseDirectory);
var config = Path.Combine(repo, "Data", "Configuration");
var output = Path.Combine(repo, "Tools", "MapViewer", "out", "art");

foreach (var file in new[] { "seo.dat", "ia.dat" })
    if (!File.Exists(Path.Combine(client, file)))
    {
        Console.Error.WriteLine($"Couldn't find {file} in {client}. Pass the Dark Ages client folder as the first argument.");

        return 1;
    }

Directory.CreateDirectory(output);

// every map file the server's places use
var templateKeys = Directory.EnumerateFiles(Path.Combine(config, "MapInstances"), "instance.json", SearchOption.AllDirectories)
                            .Select(path => JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("templateKey").ToString())
                            .Distinct()
                            .ToList();

var todo = new List<(string Key, int Width, int Height, string Lod, string Picture)>();

foreach (var key in templateKeys)
{
    var templatePath = Path.Combine(config, "Templates", "Maps", $"{key}.json");
    var lod = Path.Combine(config, "MapData", $"lod{key}.map");

    if (!File.Exists(templatePath) || !File.Exists(lod))
        continue;

    var template = JsonDocument.Parse(File.ReadAllText(templatePath)).RootElement;
    var picture = Path.Combine(output, $"{key}.webp");

    var width = template.GetProperty("width").GetInt32();
    var height = template.GetProperty("height").GetInt32();

    if (File.Exists(picture) && (File.GetLastWriteTimeUtc(picture) > File.GetLastWriteTimeUtc(lod)) && HasRightSize(picture, width, height))
        continue;

    todo.Add((key, width, height, lod, picture));
}

Console.WriteLine($"{templateKeys.Count} maps, {todo.Count} to draw");

if (todo.Count == 0)
    return 0;

var failed = new ConcurrentBag<string>();
var done = 0;
var timer = Stopwatch.StartNew();

// a few workers, biggest maps first. Each has its own copy of the archives, because DALib's reader can't be shared
// between threads, and there are only a few so the computer stays usable (each copy is about 120 MB)
var workers = Math.Max(1, Math.Min(4, Environment.ProcessorCount / 2));
var queue = new ConcurrentQueue<(string Key, int Width, int Height, string Lod, string Picture)>(
    todo.OrderByDescending(map => map.Width * map.Height));

var tasks = Enumerable.Range(0, workers)
                      .Select(_ => Task.Run(() =>
                      {
                          using var seo = DataArchive.FromFile(Path.Combine(client, "seo.dat"), true, false);
                          using var ia = DataArchive.FromFile(Path.Combine(client, "ia.dat"), true, false);

                          while (queue.TryDequeue(out var map))
                          {
                              try
                              {
                                  var mapFile = MapFile.FromFile(map.Lod, map.Width, map.Height);
                                  using var image = Draw(mapFile, seo, ia);
                                  using var data = image.Encode(SKEncodedImageFormat.Webp, 85);
                                  var temp = map.Picture + ".tmp";
                                  File.WriteAllBytes(temp, data.ToArray());
                                  File.Move(temp, map.Picture, true);
                              } catch (Exception e)
                              {
                                  failed.Add($"{map.Key}: {e.Message}");
                              }

                              var count = Interlocked.Increment(ref done);

                              if ((count % 20 == 0) || (count == todo.Count))
                                  Console.WriteLine($"  {count}/{todo.Count} drawn ({timer.Elapsed.TotalSeconds:0} s)");
                          }
                      }))
                      .ToArray();

Task.WaitAll(tasks);

foreach (var failure in failed)
    Console.WriteLine("Couldn't draw " + failure);

return failed.IsEmpty ? 0 : 1;

static bool HasRightSize(string picture, int width, int height)
{
    using var codec = SKCodec.Create(picture);

    return codec?.Info.Width == (width + height) * 28;
}

// the first 12 pictures of each set only mark invisible walls: the game never draws them
static bool IsInvisibleWall(int foreground) => foreground is (> 0 and <= 12) or (>= 10000 and <= 10012);

// DALib only draws square maps right: others get cut off or moved. So those are drawn as part of a square, then cut to size
static SKImage Draw(MapFile map, DataArchive seo, DataArchive ia)
{
    for (var x = 0; x < map.Width; x++)
        for (var y = 0; y < map.Height; y++)
        {
            var tile = map.Tiles[x, y];

            map.Tiles[x, y] = new MapTile
            {
                Background = tile.Background,
                LeftForeground = IsInvisibleWall(tile.LeftForeground) ? 0 : tile.LeftForeground,
                RightForeground = IsInvisibleWall(tile.RightForeground) ? 0 : tile.RightForeground
            };
        }

    if (map.Width == map.Height)
        return Graphics.RenderMap(map, seo, ia);

    const int STEP = 28;
    const int HEADROOM = 512;
    var side = Math.Max(map.Width, map.Height);
    var square = new MapFile(side, side);

    for (var x = 0; x < side; x++)
        for (var y = 0; y < side; y++)
            square.Tiles[x, y] = (x < map.Width) && (y < map.Height) ? map.Tiles[x, y] : new MapTile();

    using var full = Graphics.RenderMap(square, seo, ia);
    var width = (map.Width + map.Height) * STEP;
    var bottom = HEADROOM + (map.Width + map.Height) * STEP / 2;
    using var surface = SKSurface.Create(new SKImageInfo(width, bottom));

    // leave out the empty tiles that fill up the square: everything below the two lower edges of the floor
    using var outline = new SKPath();
    outline.MoveTo(0, 0);
    outline.LineTo(width, 0);
    outline.LineTo(width, HEADROOM + map.Width * STEP / 2);
    outline.LineTo(map.Width * STEP, bottom);
    outline.LineTo(0, HEADROOM + map.Height * STEP / 2);
    outline.Close();
    surface.Canvas.ClipPath(outline);
    surface.Canvas.DrawImage(full, -(side - map.Height) * STEP, 0);

    return surface.Snapshot();
}

static string FindRepo(string start)
{
    for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "Chaos.slnx")))
            return dir.FullName;

    throw new DirectoryNotFoundException("Couldn't find the repository folder");
}
