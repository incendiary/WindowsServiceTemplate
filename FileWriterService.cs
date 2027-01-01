using System.Diagnostics;
using System.ServiceProcess;

namespace MyWindowsService;

public sealed class FileWriterService : ServiceBase
{
    // Must match the install name in the README; it is also the event log source.
    public const string Name = "MyFileWriterService";

    private readonly FileWriter _writer;

    public FileWriterService() : this(FileWriter.DefaultPath)
    {
    }

    public FileWriterService(string outputPath)
    {
        ServiceName = Name;
        _writer = new FileWriter(outputPath);
    }

    protected override void OnStart(string[] args)
    {
        try
        {
            _writer.Write();
        }
        catch (Exception ex)
        {
            try
            {
                EventLog.WriteEntry($"Start failed writing to '{_writer.OutputPath}': {ex.Message}", EventLogEntryType.Error);
            }
            catch (Exception)
            {
                // A logging failure must not hide the original error.
            }

            throw;
        }

        // OnStart must return promptly. Start long-running work here as a background task
        // with a CancellationToken, and override OnStop to cancel it and wait a bounded time.
    }
}
