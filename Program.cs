using System.ServiceProcess;
using MyWindowsService;

if (Environment.UserInteractive)
{
    Console.Error.WriteLine($"{FileWriterService.Name} must be installed as a Windows service; it cannot run from a console.");
    return 1;
}

ServiceBase.Run(new FileWriterService());
return Environment.ExitCode;
