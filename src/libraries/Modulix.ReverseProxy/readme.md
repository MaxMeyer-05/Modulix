# Modulix - Reverse Proxy

Dynamic in-memory YARP route and cluster management for Modulix modules.

## Setup

Reference the project directly, or add the package from a configured NuGet source:

```xml
<PackageReference Include="Modulix.ReverseProxy" Version="2.0.0" />
```

Register and map the proxy in an ASP.NET Core application:

```csharp
using Modulix.ReverseProxy;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAuthorization();
builder.Services.AddReverseProxyServices();

var app = builder.Build();
app.UseAuthorization();
app.MapModulixReverseProxy();
app.Run();
```

Inject `IReverseProxyService` to populate or update `ProxyModuleDefinition` instances with `UpdateModules` or `UpsertModule`, and remove routes with `RemoveModule`. No module routes exist until definitions are provided.

Each route matches its endpoint's HTTP method and module base path, strips the base-path prefix, and forwards to the configured localhost container port. The routes use YARP's anonymous authorization policy; protect endpoints in the hosted module when authentication is required.

## changelog

### 2.0.0
- Added multi-targeting for .NET 10 and .NET 11.

### 1.0.1
- Removed unnecessary FileVersion and AssemblyVersion from the project file.

### 1.0.0
- Initial release of the Modulix Reverse Proxy library.
