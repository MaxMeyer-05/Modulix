# Modulix

Modulix is a .NET platform for hosting and managing modular web applications in Docker containers. It combines a management API and reverse proxy with a web frontend, an endpoint scanner, and reusable client and infrastructure libraries.

## Features

- Upload published .NET applications as ZIP archives, manage their versions, and roll back when needed.
- Discover ASP.NET Core controller endpoints in an isolated scanner container and review differences before activation.
- Start and stop module containers, inspect their status and resource usage, and preserve module data across versions.
- Route requests to active module endpoints through a dynamically configured YARP reverse proxy.
- Manage modules, endpoints, the scan queue, and application logs through a Razor Pages frontend.

## Requirements

- .NET 10 SDK. With the .NET 11 SDK installed, all projects additionally build for `net11.0`; `dotnet publish` requires `-f net10.0` or `-f net11.0`.
- Docker Engine or Docker Desktop configured for Linux containers. The daemon must be able to access the module storage directory.
- A Keycloak-compatible identity provider for the web frontend. The server can provision a local Keycloak and PostgreSQL stack automatically, or use an existing OpenID Connect provider.
- Write access to the SQLite database, module storage, and application log directories.
- Port `8080` available when using the automatically provisioned Keycloak stack.

## Quick Start

Run the following PowerShell commands from the repository root. On Linux or macOS, use `/` instead of `\` in the paths.

1. Build the solution:

   ```powershell
   dotnet build .\Modulix.slnx
   ```

2. Configure the [server](./src/Modulix/readme.md#configuration) and the [web frontend](./src/Modulix.Web/readme.md#configuration). Their `appsettings.Template.json` files document the settings; use an `appsettings.Development.json` file or .NET User Secrets for local values. Do not overwrite an existing local configuration or commit credentials.

   For an existing identity provider, disable automatic Keycloak provisioning in the server configuration. Configure the frontend with the same authority, matching client credentials, and the server API URL.

3. Start the server and frontend in separate terminals:

   ```powershell
   dotnet run --project .\src\Modulix --launch-profile http
   ```

   ```powershell
   dotnet run --project .\src\Modulix.Web --launch-profile http
   ```

4. Open the frontend at `http://localhost:5038`. In the development environment, the server exposes Swagger UI at `http://localhost:5284/swagger` and OpenAPI at `http://localhost:5284/openapi/v1.json`.

The server pulls its scanner image on the first scan if it is not already available locally. See the [scanner README](./src/Modulix.Scanner/readme.md) for a local image build.

## Project Structure

- [Source projects](./src/readme.md)
  - [Modulix](./src/Modulix/readme.md): management API, module lifecycle, and reverse proxy host.
  - [Modulix.Web](./src/Modulix.Web/readme.md): Razor Pages management frontend.
  - [Modulix.Scanner](./src/Modulix.Scanner/readme.md): endpoint discovery CLI and scanner image.
  - [Libraries](./src/libraries/readme.md): HTTP client, shared contracts, Docker services, and reverse proxy services.
- [Tests](./tests): xUnit test projects for the server, scanner, and Docker library.
- [Documentation guides](./docs): entry points for the server, frontend, client, Docker, and reverse proxy documentation.

Each project README contains its own setup information and changelog.

## Testing

Run all test projects in the solution from the repository root:

```powershell
dotnet test .\Modulix.slnx
```
