# Modulix - Client Abstraction

Shared contracts for the Modulix management API and HTTP client.

## Contents

- `IModulixApi` and the module, module-version, sub-endpoint, and scanner client interfaces.
- Request and response DTOs, pagination and query models, and status enums.

## Setup

Reference the project directly, or add the package from a configured NuGet source:

```xml
<PackageReference Include="Modulix.Client.Abstraction" Version="2.0.0" />
```

The abstraction defines the contracts; use `Modulix.Client` for the HTTP implementation.

## changelog

### 2.0.0
- Added Dockerfile template DTOs and client contracts, and added template selection to module and version upload contracts.
- Renamed management client interfaces to resource-based names.
- Added multi-targeting for .NET 10 and .NET 11.

### 1.2.0
- Added `ModuleStatsDto` and `IModuleManagementClient.GetModuleStatsAsync` for live module container statistics.
- Added `UpdateSubEndpointStatusDto` and extended `ISubEndpointManagementClient` with `UpdateSubEndpointStatusAsync` and `DeleteSubEndpointAsync`.

### 1.1.3
- Removed `GetModuleContainerLogsAsync` from `IModuleManagementClient`.

### 1.1.2
- Added `GetModuleContainerLogsAsync` (with optional `tail` parameter) to `IModuleManagementClient`.

### 1.1.1
- Added `PagedResultDto<T>` and `PaginationQueryDto` pagination contracts and updated client interfaces for paged list requests.

### 1.1.0
- Added client interfaces and DTOs for module versions, scanner, and sub-endpoint management.
- Added start, stop, and rollback support to `IModuleManagementClient`.

### 1.0.0
- Initial release of the Modulix HTTP client abstraction library.
