namespace Chaos.IO.FileSystem;

/// <summary>
///     Provides extensions for <see cref="System.IO.Directory" />
/// </summary>
public static class DirectoryEx
{
    /// <summary>
    ///     Gets the path of the directory that belongs to a name whose capital letters don't matter, such as the name of a
    ///     character. On Linux "Bob" and "bob" would otherwise be two different directories
    /// </summary>
    /// <param name="parent">
    ///     The directory to look in
    /// </param>
    /// <param name="name">
    ///     The name
    /// </param>
    /// <returns>
    ///     The path of the directory if there already is one, even if its name has capital letters, otherwise the path to
    ///     create it at, which is always in lower case
    /// </returns>
    public static string GetPathIgnoringCase(string parent, string name)
    {
        var path = Path.Combine(parent, name.ToLowerInvariant());

        if (Directory.Exists(path) || !Directory.Exists(parent))
            return path;

        //directories that were made before names were saved in lower case
        return Directory.EnumerateDirectories(parent)
                        .Order(StringComparer.Ordinal)
                        .FirstOrDefault(directory => Path.GetFileName(directory).Equals(name, StringComparison.OrdinalIgnoreCase))
               ?? path;
    }
}
