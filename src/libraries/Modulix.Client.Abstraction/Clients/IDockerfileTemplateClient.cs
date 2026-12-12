using Modulix.Client.Models.Dtos;

namespace Modulix.Client.Clients;

/// <summary>Provides access to reusable Dockerfile templates.</summary>
public interface IDockerfileTemplateClient
{
    /// <summary>Lists the available templates.</summary>
    Task<HttpResponseMessage> GetDockerfileTemplatesAsync(CancellationToken ct = default, string? authToken = null);

    /// <summary>Gets a template by ID.</summary>
    Task<HttpResponseMessage> GetDockerfileTemplateAsync(int id, CancellationToken ct = default, string? authToken = null);

    /// <summary>Uploads a new template.</summary>
    Task<HttpResponseMessage> CreateDockerfileTemplateAsync(CreateDockerfileTemplateDto dto, CancellationToken ct = default, string? authToken = null);

    /// <summary>Replaces a custom template.</summary>
    Task<HttpResponseMessage> UpdateDockerfileTemplateAsync(int id, UpdateDockerfileTemplateDto dto, CancellationToken ct = default, string? authToken = null);

    /// <summary>Deletes a custom template.</summary>
    Task<HttpResponseMessage> DeleteDockerfileTemplateAsync(int id, CancellationToken ct = default, string? authToken = null);
}
