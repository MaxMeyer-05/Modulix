using System.Globalization;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Http;
using Modulix.Client.Clients;
using Modulix.Client.Models.Dtos;

namespace Modulix.Client;

internal partial class ModulixApi : IDockerfileTemplateClient
{
    private const string DockerfileEndpoint = "api/v1/dockerfiles";

    public Task<HttpResponseMessage> GetDockerfileTemplatesAsync(CancellationToken ct = default, string? authToken = null)
        => _httpClient.SendRequestAsync(HttpMethod.Get, DockerfileEndpoint, authToken: authToken, ct: ct);

    public Task<HttpResponseMessage> GetDockerfileTemplateAsync(int id, CancellationToken ct = default, string? authToken = null)
        => _httpClient.SendRequestAsync(HttpMethod.Get, DockerfileUri(id), authToken: authToken, ct: ct);

    public Task<HttpResponseMessage> GetDockerfileTemplateContentAsync(int id, CancellationToken ct = default, string? authToken = null)
        => _httpClient.SendRequestAsync(HttpMethod.Get, $"{DockerfileUri(id)}/content", authToken: authToken, ct: ct);

    public Task<HttpResponseMessage> DeleteDockerfileTemplateAsync(int id, CancellationToken ct = default, string? authToken = null)
        => _httpClient.SendRequestAsync(HttpMethod.Delete, DockerfileUri(id), authToken: authToken, ct: ct);

    public Task<HttpResponseMessage> CreateDockerfileTemplateAsync(CreateDockerfileTemplateDto dto, CancellationToken ct = default, string? authToken = null)
        => SendDockerfileAsync(HttpMethod.Post, DockerfileEndpoint, dto.FileName, dto.Description, dto.Content, authToken, ct);

    public Task<HttpResponseMessage> UpdateDockerfileTemplateAsync(int id, UpdateDockerfileTemplateDto dto, CancellationToken ct = default, string? authToken = null)
        => SendDockerfileAsync(HttpMethod.Put, DockerfileUri(id), dto.FileName, dto.Description, dto.Content, authToken, ct);

    private static string DockerfileUri(int id) => $"{DockerfileEndpoint}/{id.ToString(CultureInfo.InvariantCulture)}";

    private async Task<HttpResponseMessage> SendDockerfileAsync(
        HttpMethod method, string uri, string fileName, string? description, IFormFile? file, string? authToken, CancellationToken ct)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(fileName), nameof(CreateDockerfileTemplateDto.FileName));
        if (description is not null)
            content.Add(new StringContent(description), nameof(CreateDockerfileTemplateDto.Description));
        if (file is not null)
            content.Add(new StreamContent(file.OpenReadStream()), nameof(CreateDockerfileTemplateDto.Content), Path.GetFileName(file.FileName));

        using var request = new HttpRequestMessage(method, uri) { Content = content };
        if (!string.IsNullOrWhiteSpace(authToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authToken);
        return await _httpClient.SendAsync(request, ct);
    }
}
