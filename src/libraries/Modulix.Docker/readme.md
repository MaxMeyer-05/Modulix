# Modulix - Docker

Docker client registration and container management services for the Modulix platform.

## Features

- Build and manage module images and containers, including their network, persistent data mount, and resource statistics.
- Provision the bundled Keycloak and PostgreSQL containers.
- Connect to Docker or a compatible Podman socket.

## Setup

Reference the project directly, or add the package from a configured NuGet source:

```xml
<PackageReference Include="Modulix.Docker" Version="2.0.0" />
```

In an ASP.NET Core application, bind the Docker settings before registering the services:

```csharp
using Modulix.Docker;

builder.Services.Configure<DockerSettings>(
    builder.Configuration.GetSection(DockerSettings.SectionName));
builder.Services.AddDockerServices();
```

`Docker:SocketUri` selects a custom daemon socket. When unset, the library uses `npipe://./pipe/docker_engine` on Windows and `unix:///var/run/docker.sock` elsewhere. The server also uses `Docker:MaxConcurrentScans` to limit scanner concurrency.

The daemon must be able to access the host directories used for module build contexts and bind mounts. The module image template uses `mcr.microsoft.com/dotnet/aspnet:10.0`; its network and image are not configurable through `DockerSettings`.

## changelog

### 2.0.0
- Added Dockerfile template support for building module images, including configurable base image, entry assembly, and port placeholders.
- Added multi-targeting for .NET 10 and .NET 11.

### 1.2.0
- Added `ContainerStats` and `IDockerService.GetContainerStatsAsync` / `DockerService.GetContainerStatsAsync` to inspect live container CPU %, memory usage/limit (MiB), uptime, and exit code.
- Extracted Docker image cleanup, host data directory setup, and port probing helpers into `DockerExtension` and registered it in `DockerRegistration.AddDockerServices`.

### 1.1.3
- Mounted a persistent, version-independent host data directory (`<hostDataPath>:/app/data`) into module containers in `DockerService.BuildContainerAsync` and configured write permissions for `APP_UID`.
- Removed `GetContainerLogsAsync` from `IDockerService` and `DockerService`.

### 1.1.2
- Added `GetContainerLogsAsync` and `IsContainerRunningAsync` to `IDockerService` / `DockerService`, and enhanced `WaitUntilReadyAsync` with TCP port readiness checks for containers without a `HEALTHCHECK`.
- Added configurable `DockerOptions.SocketUri` support in `DockerRegistration.AddDockerServices`.
- Improved Podman/Docker compatibility by using `Force = true` and handling conflicts during image deletion (`TryDeleteImageAsync`) and rootless network teardown errors in `StopContainerAsync`.

### 1.1.0
- Added `TryRemoveModuleContainerAsync` for safe module container cleanup with timeout handling.

### 1.0.0
- Initial release of the Modulix Docker library.
