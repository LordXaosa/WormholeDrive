namespace WormholeDrive.Game;

/// <summary>Writes a settings file whole or not at all: never half a file if the game or the server is stopped while it writes.</summary>
internal static class SafeFile
{
    public static void Write(string path, string text)
    {
        // (A file its owner made read-only is left alone, also where the system would let it be replaced.)
        if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReadOnly) != 0)
            throw new UnauthorizedAccessException($"{Path.GetFileName(path)} is read-only");
        string next = $"{path}.{Guid.NewGuid():N}.writing"; // (its own for every write: two at once don't trip over each other)
        try
        {
            File.WriteAllText(next, text);
            File.Move(next, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(next))
                File.Delete(next);
        }
    }
}
