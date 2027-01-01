namespace MyWindowsService;

public sealed class FileWriter
{
    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "WindowsServiceTemplate",
        "output.txt");

    public FileWriter(string outputPath)
    {
        // A service starts in System32, so a relative path would resolve there.
        if (!Path.IsPathFullyQualified(outputPath))
        {
            throw new ArgumentException($"The output path must be absolute: '{outputPath}'.", nameof(outputPath));
        }

        OutputPath = outputPath;
    }

    public string OutputPath { get; }

    /// <summary>Appends one line to the output file, so earlier output survives a restart.</summary>
    public void Write()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath)!);
            File.AppendAllText(OutputPath, $"{DateTimeOffset.Now:O} Service started.{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"Could not write to '{OutputPath}': {ex.Message}", ex);
        }
    }
}
