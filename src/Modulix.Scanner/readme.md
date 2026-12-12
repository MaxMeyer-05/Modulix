# Modulix - Scanner

CLI tool that inspects a published module's entry assembly and reports its ASP.NET Core controller endpoints.

## Endpoint Discovery

The target directory must contain exactly one matching entry assembly and `.runtimeconfig.json` pair at its root, plus the assembly's dependencies. The scanner examines controller actions in that entry assembly; minimal API routes and controllers in other assemblies are not discovered.

On success, the scanner writes JSON to standard output:

```json
{"entryAssemblyFileName":"Example.Module.dll","discoveredEndpoints":[{"httpMethod":"GET","endpointPath":"/health"}]}
```

Exit code `0` indicates success, `1` indicates a missing or invalid directory, and `2` indicates a scan failure. Errors are written to standard error.

## Setup

Run the scanner directly from the repository root, replacing the path with an absolute path to a published module:

```powershell
dotnet run --project .\src\Modulix.Scanner -- C:\path\to\published-module
```

Direct execution loads the module assembly in the scanner process. Only scan trusted files this way. The Modulix server instead runs the scanner in a separate container with networking disabled, a read-only module mount, and Linux capabilities dropped.

To build the image under the exact tag used by the server:

```powershell
docker build -t ghcr.io/maxmeyer-05/modulix-scanner:latest -f .\src\Modulix.Scanner\Dockerfile .\src\Modulix.Scanner
```

## changelog

### 2.0.0
- Added multi-targeting for .NET 10 and .NET 11.

### 1.0.1
- Fixed assembly resolution for local `Microsoft.AspNetCore.*` and `Microsoft.Extensions.*` package dependencies in the module directory when not present in the shared runtime.

### 1.0.0
- Initial release of the Modulix endpoint scanner.
