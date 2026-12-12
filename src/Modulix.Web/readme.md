# Modulix - Web

ASP.NET Core Razor Pages frontend for administering a Modulix server.

## Features

- View the dashboard, module details, container statistics, and module versions.
- Upload modules, start or stop them, deploy versions, and perform rollbacks.
- Upload, replace, and delete custom templates under **Dockerfile templates**. In **Add module** or **Update module files**, choose a built-in or custom template, or leave the archive Dockerfile option selected.
- Review discovered endpoints, manage individual endpoints, and inspect the scan queue.
- Browse and filter the frontend's local application logs.

## Configuration

Use [appsettings.Template.json](./appsettings.Template.json) as a reference. If you do not already have local settings, create `appsettings.Development.json` from the template. Alternatively, use .NET User Secrets or environment variables, with `__` separating nested keys. Do not commit client secrets.

| Setting | Template value | Purpose |
| --- | --- | --- |
| `ModulixApi:BaseUrl` | `PLACEHOLDER_FOR_MODULIX_API_BASE_URL` | Base URL of the server API, for example `http://localhost:5284`. |
| `Authorization:Authority` | `<authority-url>` | OpenID Connect authority; it must match the authority used by the server. |
| `Authorization:Service:ClientId` | `modulix_Service` | Client ID for backend API requests using client credentials. |
| `Authorization:Service:ClientSecret` | placeholder | Secret for the service client. |
| `Authorization:Client:ClientId` | `modulix_Client` | Client ID for interactive sign-in. |
| `Authorization:Client:ClientSecret` | placeholder | Secret for the interactive client. |
| `Https:Enabled` | `false` | Enable HTTPS redirection and HSTS outside development. |
| `Https:Port` | `7062` | Port used for HTTPS redirection. |
| `Https:CertificatePath`, `Https:CertificatePassword` | placeholders | Optional Kestrel PFX certificate and password. |
| `Serilog` | console and rolling files | Logging configuration; the template retains 30 daily files under `logs`. |

Interactive sign-in uses OpenID Connect authorization code flow with PKCE. API requests use client credentials, with the token endpoint derived as `<authority>/protocol/openid-connect/token`; the provider must support this Keycloak-compatible endpoint. Configure both clients in the identity provider, give the service token the audience expected by the server, and allow the frontend's redirect URI, such as `http://localhost:5038/signin-oidc`.

When the server provisions Keycloak automatically, its authority contains the host IP selected at runtime. Use that exact authority in the web configuration and ensure the client credentials and redirect URI match the provisioned realm.

## Setup

With the server and identity provider available, run from the repository root:

```powershell
dotnet run --project .\src\Modulix.Web --launch-profile http
```

Open `http://localhost:5038`. The `https` launch profile also exposes `https://localhost:7062`; allow its `/signin-oidc` redirect URI in the identity provider and configure a trusted certificate as appropriate.

## changelog

### 2.0.0
- Added a Dockerfile Templates page to create, view, rename, and delete custom templates, with built-in template badges and inline error and success feedback.
- Added template selection when creating a module or updating its files.
- Added multi-targeting for .NET 10 and .NET 11.

### 1.2.0
- Displayed live container resource metrics (CPU usage %, memory usage/limit in MiB, container uptime, and last exit code) in the **Runtime & storage** section on `/modules/{id}`.
- Added inline actions on `/modules/{id}` (`_DetailEndpoints.cshtml`) to activate, deactivate, and delete individual module sub-endpoints.
- Removed the overview metric cards from the Modules, Scan Queue, and API Endpoints pages and moved status/state filtering into the page toolbars.

### 1.1.3
- Surfaced `SubEndpointDiscrepancyReportDto` details (`Extra`, `Missing`, and `Matched` endpoints) on `/modules/{id}` and in the endpoint confirmation dialog, defaulting `Extra` endpoints to confirm and `Missing` endpoints to remove.
- Hid unavailable/blocked action buttons across module details, dialogs, pagination, and log views instead of rendering them disabled.
- Allowed entering initial sub-endpoint paths without a leading `/` during module creation and removed the module container logs section.

### 1.1.2
- Added container logs viewer section on the module detail page (`/modules/{id}`) with tail line selection, line wrapping, refresh, and `.log` file download.
- Added a prominent failure alert banner on `/modules/{id}` when a module container is in `Failed` status.
- Split `DetailModel` and `Detail.cshtml` into focused partial classes and Razor partial views.

### 1.1.1
- Added pagination controls and page-size selection to the Modules, API Endpoints, and Module Detail pages.
- Updated dashboard and management views to consume paged API responses (`PagedResultDto<T>`).

### 1.1.0
- Added module start, stop, and version rollback actions in the UI.
- Added sub-endpoint management and endpoint scan confirmation with improved error handling.

### 1.0.1
- Minor bug fixes and https support.

### 1.0.0
- Initial release of the Modulix web frontend.