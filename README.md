# WindowsServiceTemplate

A minimal C# (.NET 10) Windows Service template demonstrating the classic `ServiceBase` pattern. Intended as a starting point: clone it, rename the namespace, and replace the example work with your own.

> **Note:** This repository was prepared with heavy assistance from Claude Code (Anthropic). Things should work, but in some cases the output hasn't been verified on a live Windows machine. PRs and fixes are very welcome.

---

## What it does

On each start the service appends one timestamped line to `C:\ProgramData\WindowsServiceTemplate\output.txt` and then idles. It appends rather than overwrites, so earlier output survives a restart. A failed write makes the start fail, and the service tries to record the reason and path in the Application event log.

The point is the scaffold, not the business logic:

| File | Contents |
|---|---|
| `Program.cs` | Entry point. From a console it says the service must be installed, and exits non-zero. |
| `FileWriterService.cs` | The service. Long-running work starts here, in the background, with cancellation. |
| `FileWriter.cs` | The example work and the one setting, the output path (`DefaultPath`). |

If you change the output path, change the folder in the install steps to match.

---

## Prerequisites

- A Windows version that .NET 10 supports
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) to build; the .NET 10 runtime to run
- Visual Studio (a version that supports .NET 10) **or** the `dotnet` CLI
- PowerShell (Administrator) for service installation

---

## Setup

### Build

Either open `WindowsServiceTemplate.csproj` in Visual Studio and build the solution (`Ctrl+Shift+B`), or run:

```powershell
dotnet build WindowsServiceTemplate.csproj -c Release
```

### Install the service

Open PowerShell as **Administrator** in the repository folder. The service runs as the low-privilege `LocalService` account, from a folder that only administrators can change.

```powershell
& {
$ErrorActionPreference = "Stop"
$dir  = "$env:ProgramFiles\WindowsServiceTemplate"
$data = "$env:ProgramData\WindowsServiceTemplate"
dotnet publish WindowsServiceTemplate.csproj -c Release -o $dir
if ($LASTEXITCODE -ne 0) { throw "Publish failed" }

# Output folder: SYSTEM and Administrators full control, LocalService modify, nobody else.
New-Item -ItemType Directory -Force $data
# Any user can create folders in ProgramData: never change permissions through a planted link.
if ((Get-Item $data -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "$data is a link. Remove it first." }
icacls $data /setowner "*S-1-5-32-544" /T /L
if ($LASTEXITCODE -ne 0) { throw "Could not set permissions on $data" }
icacls $data /reset /T /L
if ($LASTEXITCODE -ne 0) { throw "Could not set permissions on $data" }
icacls $data /inheritance:r /grant:r "*S-1-5-18:(OI)(CI)F" "*S-1-5-32-544:(OI)(CI)F" "*S-1-5-19:(OI)(CI)M" /L
if ($LASTEXITCODE -ne 0) { throw "Could not set permissions on $data" }

# The event log source needs an administrator to create it; LocalService cannot.
if (-not [System.Diagnostics.EventLog]::SourceExists("MyFileWriterService")) {
    New-EventLog -LogName Application -Source "MyFileWriterService"
}

New-Service -Name "MyFileWriterService" `
  -BinaryPathName "`"$dir\WindowsServiceTemplate.exe`"" `
  -DisplayName "My File Writer Service" `
  -StartupType Automatic
sc.exe config MyFileWriterService obj= "NT AUTHORITY\LocalService"
if ($LASTEXITCODE -ne 0) {
    sc.exe delete MyFileWriterService
    throw "Could not set the service account, so the service was removed"
}

Start-Service -Name "MyFileWriterService"
}
```

`New-EventLog` is a Windows PowerShell cmdlet, so run these steps in Windows PowerShell 5.1 rather than PowerShell 7. Paste the whole block, including `& {` and `}`, so that a failed step stops the ones after it.

### Stop and uninstall the service

```powershell
Stop-Service -Name "MyFileWriterService"
sc.exe delete MyFileWriterService
```

The program, output folder and event log source stay until you remove them.

---

## Running tests

> The tests that construct the service need Windows, because of `ServiceBase`.

```powershell
dotnet test WindowsServiceTemplate.Tests\
```

The tests cover the file work (default path, folder creation, rejected paths, failed and repeated writes) and starting the service. CI also publishes, installs, starts, stops and removes the service on a Windows runner.

---

## Pre-commit hooks (recommended)

This repo ships a `.pre-commit-config.yaml` that runs [GitLeaks](https://github.com/gitleaks/gitleaks) (secret scanning) and `dotnet format` before every commit.

```powershell
# Install pre-commit (once, requires Python)
pip install pre-commit
pre-commit install
```

After that, hooks run automatically on `git commit`.

---

## Checks

Every pull request, and a weekly run, scans for secrets (GitLeaks and TruffleHog), checks formatting, runs the tests and smoke-tests the installed service.

---

## Contributing

PRs welcome. Please install the pre-commit hooks before your first commit.

---

## Authorised use and warranty

Use this only on systems you own or are authorised to manage. It comes with no warranty, and you are responsible for how you use it.

---

## Licence

[PolyForm Noncommercial 1.0.0](LICENSE). Free for non-commercial use; contact shivers.ion.0m@icloud.com about anything else.
