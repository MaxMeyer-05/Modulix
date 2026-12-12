# Modulix - Client

HTTP client implementation for the Modulix management API. It uses the interfaces and DTOs from `Modulix.Client.Abstraction`.

## Setup

Reference the project directly, or add the package from a configured NuGet source:

```xml
<PackageReference Include="Modulix.Client" Version="2.0.0" />
```

Register the client with the API base URL:

```csharp
using Modulix.Client;

builder.Services.AddModulixApi("http://localhost:5284");
```

The returned `IHttpClientBuilder` can be used to configure authentication or other HTTP handlers. Inject `IModulixApi` to access the `Module`, `ModuleVersion`, `SubEndpoint`, and `Scanner` clients. Management endpoints require a bearer token; supply it through a handler or the individual method's `authToken` argument:

```csharp
using var response = await api.Module.GetAllModulesAsync(authToken: accessToken);
response.EnsureSuccessStatusCode();
```

The methods return `HttpResponseMessage`; dispose the response and inspect its status and content.

## changelog

### 2.0.0
- Added the Dockerfile template client for listing, creating, updating, deleting, and retrieving template content.
- Renamed management client interfaces to resource-based names and added Dockerfile template selection to module and version uploads.
- Added multi-targeting for .NET 10 and .NET 11.

### 1.2.0
- Added `GetModuleStatsAsync` to `ModulixApi` (`IModuleManagementClient`) for retrieving live container resource statistics.
- Added `UpdateSubEndpointStatusAsync` and `DeleteSubEndpointAsync` to `ModulixApi` (`ISubEndpointManagementClient`) for toggling and deleting individual module sub-endpoints.

### 1.1.3
- Removed `GetModuleContainerLogsAsync` from `ModulixApi`.

### 1.1.2
- Added `GetModuleContainerLogsAsync` (with optional `tail` parameter) to `ModulixApi` for retrieving module container logs.

### 1.1.1
- Added optional `PaginationQueryDto` query parameter support to module, module version, and sub-endpoint listing methods.

### 1.1.0
- Added clients for module version, scanner, and sub-endpoint management.
- Added start, stop, and rollback methods to module management and updated operations to return `HttpResponseMessage`.

### 1.0.0
- Initial release of the Modulix HTTP client library.
