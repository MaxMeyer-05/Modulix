# Modulix - Server

ASP.NET Core management API and reverse proxy host for the Modulix platform. The server stores module metadata in SQLite, manages module containers, and coordinates endpoint discovery.

## Features

- Upload, start, stop, update, and delete modules; deploy and roll back module versions.
- Scan module assemblies in isolated containers and reconcile discovered endpoints with expected endpoints.
- Limit concurrent scans, maintain a priority-based scan queue, and expose container resource statistics.
- Update YARP routes when running modules or their active endpoints change.

## Configuration

Use [appsettings.Template.json](./appsettings.Template.json) as a reference. If you do not already have local settings, create `appsettings.Development.json` from the template. Alternatively, override settings with .NET User Secrets or environment variables such as `Authorization__Authority`. Do not commit credentials.

| Setting | Template value | Purpose |
| --- | --- | --- |
| `ConnectionStrings:ServerDatabase` | `Data Source=modulix.db` | SQLite connection string. Pending migrations run on startup. |
| `Storage:StorageBasePath` | `storage` | Root for module files and Dockerfile templates; relative paths use the application content root. |
| `Module:MaximumArchiveEntryCount` | `1000` | Maximum number of entries in an uploaded ZIP. |
| `Module:MaximumArchiveUncompressedBytes` | `536870912` | Maximum uncompressed archive size in bytes (512 MiB). |
| `Module:MaxRetainedVersionsPerModule` | `5` | Maximum retained versions; `0` disables the limit. Old inactive versions are removed when a new version is activated. |
| `Docker:SocketUri` | `null` | Optional Docker or Podman socket URI. The default is `npipe://./pipe/docker_engine` on Windows and `unix:///var/run/docker.sock` elsewhere. |
| `Docker:MaxConcurrentScans` | `4` | Maximum number of scanner containers running concurrently. |
| `Authorization:AutoProvisionContainer` | `true` | Provision a local Keycloak and PostgreSQL stack in the background. |
| `Authorization:Authority` | `<authority-url>` | OpenID Connect authority for an externally configured provider. |
| `Authorization:Audience` | `<audience>` | Expected JWT audience for an externally configured provider; a null or empty value disables audience validation. |
| `Https:Enabled` | `false` | Enable HTTPS redirection and HSTS outside development. |
| `Https:Port` | `7142` | Port used for HTTPS redirection. |
| `Https:CertificatePath`, `Https:CertificatePassword` | placeholders | Optional Kestrel PFX certificate and password. |
| `Serilog` | console and rolling files | Logging configuration; the template retains 30 daily files under `logs`. |

With `Authorization:AutoProvisionContainer` enabled, the server attempts to start the bundled Keycloak and PostgreSQL containers. JWT validation uses `http://<host-ip>:8080/realms/modulix` and the audience `modulix-api` instead of the configured authority and audience. The host IP is selected at runtime; check the server logs for the authority. Treat the bundled identity configuration as development setup and secure it before deployment.

To use an existing provider, disable automatic provisioning and set its authority and audience to values that match the issued tokens. For example, from the repository root:

```powershell
dotnet user-secrets set "Authorization:AutoProvisionContainer" "false" --project .\src\Modulix
dotnet user-secrets set "Authorization:Authority" "https://identity.example.com/realms/modulix" --project .\src\Modulix
dotnet user-secrets set "Authorization:Audience" "modulix-api" --project .\src\Modulix
```

Replace the example authority and audience with the values for your provider. The web frontend additionally expects a Keycloak-compatible token endpoint; see its [configuration guide](../Modulix.Web/readme.md#configuration).

## Setup

From the repository root, start the API with the HTTP development profile:

```powershell
dotnet run --project .\src\Modulix --launch-profile http
```

The API listens at `http://localhost:5284`. The `https` launch profile also exposes `https://localhost:7142`; configure a trusted development certificate or the optional Kestrel certificate as appropriate. In development, Swagger UI is available at `/swagger` and OpenAPI at `/openapi/v1.json`.

The server uses the fixed scanner image `ghcr.io/maxmeyer-05/modulix-scanner:latest`, pulling it if necessary. When a module does not include a Dockerfile, its image uses the bundled ASP.NET Core 10 Dockerfile template. Module containers use the `modulix-network` network. These are not `Docker` configuration settings.

## Module Lifecycle

1. Upload a ZIP containing a published .NET application, including its entry assembly, matching `.runtimeconfig.json`, and dependencies. The upload request is limited to 50 MiB; archive entry count, uncompressed size, and extraction paths are validated separately.
2. The server scans the extracted files in a network-disabled container with a read-only mount. The scanner discovers controller routes in the entry assembly; it does not discover minimal API routes.
3. If discovered and expected endpoints differ, review the discrepancy and confirm the endpoints before the module is provisioned. Scans exceeding the concurrency limit wait in an in-memory priority queue.
4. Module versions are stored under `<storage-root>\modules\<moduleId>\versions\<version>`. The separate `<storage-root>\modules\<moduleId>\data` directory is mounted at `/app/data` and persists across version updates and rollbacks.

Routes for running modules and active endpoints are updated dynamically. The proxy removes the module base-path prefix before forwarding to the container on localhost. Proxy routes use YARP's anonymous policy; a module must enforce its own authorization where required.

## Management API

The management controllers require a JWT bearer token. Lists of modules, versions, and endpoints support pagination where indicated by the API schema.

| Method | Route | Purpose |
| --- | --- | --- |
| `GET` | `/api/v1/modules` | List modules. |
| `GET` | `/api/v1/modules/{moduleId}` | Get module details. |
| `GET` | `/api/v1/modules/{moduleId}/stats` | Get container resource statistics. |
| `POST` | `/api/v1/modules` | Upload a module archive. |
| `POST` | `/api/v1/modules/{moduleId}/start` | Start a module. |
| `POST` | `/api/v1/modules/{moduleId}/stop` | Stop a module. |
| `PUT` | `/api/v1/modules/{moduleId}` | Update module metadata. |
| `DELETE` | `/api/v1/modules/{moduleId}` | Delete a module and its stored resources. |
| `GET` | `/api/v1/module-versions` | List versions across modules. |
| `GET` | `/api/v1/modules/{moduleId}/versions` | List a module's versions. |
| `GET` | `/api/v1/modules/{moduleId}/versions/{version}` | Get a version. |
| `POST` | `/api/v1/modules/{moduleId}/versions` | Upload a new version. |
| `POST` | `/api/v1/modules/{moduleId}/versions/{version}/rollback` | Roll back to a version. |
| `PUT` | `/api/v1/modules/{moduleId}/versions/{version}` | Update version metadata. |
| `DELETE` | `/api/v1/modules/{moduleId}/versions/{version}` | Delete an inactive version. |
| `GET` | `/api/v1/endpoints` | List endpoints across modules. |
| `GET` | `/api/v1/modules/{moduleId}/endpoints` | List a module's endpoints. |
| `POST` | `/api/v1/modules/{moduleId}/endpoints/confirm` | Confirm endpoint discrepancies. |
| `PATCH` | `/api/v1/modules/{moduleId}/endpoints/{subEndpointId}/status` | Change an endpoint's status. |
| `DELETE` | `/api/v1/modules/{moduleId}/endpoints/{subEndpointId}` | Delete an endpoint. |
| `GET` | `/api/v1/scanner/queue` | Inspect the scan queue. |
| `DELETE` | `/api/v1/scanner/queue/{moduleId}` | Cancel a queued scan and delete its module. |
| `GET` | `/api/v1/dockerfiles` | List built-in and custom Dockerfile templates. |
| `GET` | `/api/v1/dockerfiles/{id}` | Get template metadata. |
| `GET` | `/api/v1/dockerfiles/{id}/content` | Get the raw Dockerfile (`text/plain`), including built-in templates. |
| `POST` | `/api/v1/dockerfiles` | Upload a custom template. |
| `PUT` | `/api/v1/dockerfiles/{id}` | Update a custom template; `Content` is optional and keeps the current Dockerfile when omitted. |
| `DELETE` | `/api/v1/dockerfiles/{id}` | Delete a custom template. |

Custom template uploads use multipart fields `FileName` (display name), `Description` (optional), and `Content` (Dockerfile, up to 1 MiB). Template names must be unique (case-insensitive, including built-in names); duplicates return `409 Conflict`. Metadata is stored in SQLite; uploaded files are kept under `<storage-root>/dockerfile-templates/`. The `.NET 10 Default` and `.NET 10 with SQLite Directory` templates ship with the application and are read-only.

Send optional `DockerfileTemplateId` with a module or version upload to override the archive's Dockerfile. If omitted, the archive's Dockerfile takes precedence over the default. The selected template is snapshotted per version, so editing or deleting a template does not change previously uploaded versions or rollbacks. The snapshot filename `.modulix-dockerfile-template` is reserved and must not appear at the root of uploaded archives. When building, Modulix substitutes `{{BASE_IMAGE}}` (ASP.NET Core 10), `{{ENTRY_DLL}}` (inside a quoted JSON entrypoint), and `{{PORT}}` (the assigned container port). The SQLite template expects persistent data under `/app/data`.

## changelog

### 2.0.0
- Added built-in and custom Dockerfile templates, including template snapshots per module version and `{{PORT}}` substitution.
- Added Dockerfile template management endpoints and storage configuration; renamed management API routes to resource-based routes.
- Fixed updates and rollbacks of running modules by stopping the existing container before activating its replacement, with recovery if activation fails.
- Added multi-targeting for .NET 10 and .NET 11.

### 1.2.0
- Added `GET /api/modules-management/modules/{moduleId}/stats` (`IModuleService.GetModuleStatsAsync`) to expose live container CPU %, memory usage/limit, uptime, and exit code metrics.
- Added `PATCH /api/endpoint-management/sub-endpoints/{moduleId}/{endpointId}/status` and `DELETE /api/endpoint-management/sub-endpoints/{moduleId}/{endpointId}/delete` to activate, deactivate, or delete individual module sub-endpoints with live YARP route synchronization.
- Added `Module:MaxRetainedVersionsPerModule` configuration (default `5`) and `ModuleVersionExtension` to automatically clean up the oldest inactive versions from database and disk storage when a new version is activated.

### 1.1.3
- Added version-independent persistent module data directories (`<StorageBasePath>/<moduleId>/data`) via `DirectoryExtension`, preserved across version updates and rollbacks and removed upon module deletion.
- Synchronized sub-endpoint statuses (`Active` / `Inactive`) with the module runtime lifecycle (`Running`, `Stopped`, `Failed`, `QueuedForScan`).
- Normalized user-supplied sub-endpoint paths without a leading `/` and removed the module container logs endpoint.

### 1.1.2
- Added `GET /api/modules-management/modules/{moduleId}/logs` endpoint (with optional `tail` parameter) to retrieve module container logs.
- Added runtime container state reconciliation to detect crashed `Running` containers, transition them to `Failed`, and remove stale YARP routes.
- Added `Docker:SocketUri` configuration support to `appsettings.Template.json`.

### 1.1.1
- Added pagination support (`page`, `pageSize`) to module, module version, and sub-endpoint listing endpoints.
- Explicitly reserved all management API base paths (`api/modules-management`, `api/version-management`, `api/endpoint-management`, `api/scanner-management`) against module route conflicts.
- Configured EF Core `SplitQuery` behavior for SQLite and cleaned up unused controller dependencies.

### 1.1.0
- Added module version management with backup and rollback support.
- Added endpoints for starting and stopping modules.
- Split scanner and sub-endpoint management into dedicated services and controllers.

### 1.0.1
- Minor bug fixes and https support.

### 1.0.0
- Initial release of the Modulix server and API.
