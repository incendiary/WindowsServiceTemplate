using System.Reflection;
using MyWindowsService;
using Xunit;

namespace WindowsServiceTemplate.Tests;

// Tests that construct FileWriterService need Windows; the rest run anywhere.
public sealed class FileWriterServiceTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory().FullName;

    public void Dispose()
    {
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void ServiceNameMatchesReadme()
    {
        using var service = new FileWriterService();

        Assert.Equal("MyFileWriterService", service.ServiceName);
    }

    [Fact]
    public void StartingTheServiceWritesTheFile()
    {
        string path = Path.Combine(_folder, "output.txt");
        using var service = new FileWriterService(path);

        Start(service);

        Assert.Single(File.ReadAllLines(path));
    }

    [Fact]
    public void StartingTheServiceFailsWhenTheWriteFails()
    {
        using var service = new FileWriterService(UnwritablePath());

        var ex = Assert.Throws<TargetInvocationException>(() => Start(service));

        Assert.IsType<IOException>(ex.InnerException);
    }

    [Fact]
    public void DefaultPathIsAbsoluteAndNotInADriveRoot()
    {
        string path = FileWriter.DefaultPath;

        Assert.True(Path.IsPathFullyQualified(path));
        Assert.Equal("WindowsServiceTemplate", Path.GetFileName(Path.GetDirectoryName(path)));
        Assert.NotEqual(Path.GetPathRoot(path), Path.GetDirectoryName(path));
    }

    [Fact]
    public void MissingParentFolderIsCreated()
    {
        string path = Path.Combine(_folder, "missing", "nested", "output.txt");

        new FileWriter(path).Write();

        Assert.True(File.Exists(path));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("output.txt")]
    [InlineData(@"folder\output.txt")]
    [InlineData(@"\output.txt")]
    [InlineData("C:output.txt")]
    public void EmptyAndRelativePathsAreRejected(string path)
    {
        // On Windows, "\output.txt" and "C:output.txt" depend on the current drive or folder.
        Assert.Throws<ArgumentException>(() => new FileWriter(path));
    }

    [Fact]
    public void UnwritablePathThrowsWithThePathInTheMessage()
    {
        string path = UnwritablePath();

        var ex = Assert.Throws<IOException>(() => new FileWriter(path).Write());

        Assert.Contains(path, ex.Message);
    }

    [Fact]
    public void SecondRunAppends()
    {
        string path = Path.Combine(_folder, "output.txt");

        new FileWriter(path).Write();
        string first = File.ReadAllText(path);
        new FileWriter(path).Write();

        Assert.StartsWith(first, File.ReadAllText(path));
        Assert.Equal(2, File.ReadAllLines(path).Length);
    }

    // A file where the parent folder should be: no write can succeed, even as administrator.
    private string UnwritablePath()
    {
        string blocker = Path.Combine(_folder, "blocker");
        File.WriteAllText(blocker, "");
        return Path.Combine(blocker, "output.txt");
    }

    private static void Start(FileWriterService service)
    {
        typeof(FileWriterService)
            .GetMethod("OnStart", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(service, [Array.Empty<string>()]);
    }
}
