using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Modulix.Client;
using Modulix.Client.Models.Dtos;
using Modulix.Web.Extensions;

namespace Modulix.Web.Pages.DockerfileTemplates;

public sealed class IndexModel(IModulixApi api, ILogger<IndexModel> logger) : PageModel
{
    public IReadOnlyList<DockerfileTemplateDto> Templates { get; private set; } = [];
    public bool ListLoaded { get; private set; }

    [TempData]
    public string? Feedback { get; set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        try
        {
            using var response = await api.DockerfileTemplate.GetDockerfileTemplatesAsync(ct);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.ReadApiErrorAsync(ct);
                ModelState.AddModelError(string.Empty, error.DisplayMessage);
                return;
            }

            Templates = await response.Content.ReadFromJsonAsync<List<DockerfileTemplateDto>>(ct)
                ?? throw new JsonException("The API returned an empty template list.");
            ListLoaded = true;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            logger.LogWarning(ex, "Could not load Dockerfile templates.");
            ModelState.AddModelError(string.Empty, "Dockerfile templates could not be loaded.");
        }
    }

    public Task<IActionResult> OnPostCreateAsync([FromForm] CreateDockerfileTemplateDto input, CancellationToken ct)
        => SaveAsync(() => api.DockerfileTemplate.CreateDockerfileTemplateAsync(input, ct), "Dockerfile template created.", ct);

    public Task<IActionResult> OnPostUpdateAsync(int id, [FromForm] UpdateDockerfileTemplateDto input, CancellationToken ct)
        => SaveAsync(() => api.DockerfileTemplate.UpdateDockerfileTemplateAsync(id, input, ct), "Dockerfile template updated.", ct);

    public Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
        => SaveAsync(() => api.DockerfileTemplate.DeleteDockerfileTemplateAsync(id, ct), "Dockerfile template deleted.", ct);

    private async Task<IActionResult> SaveAsync(Func<Task<HttpResponseMessage>> send, string successMessage, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                using var response = await send();
                if (response.IsSuccessStatusCode)
                {
                    Feedback = successMessage;
                    return RedirectToPage();
                }

                var error = await response.ReadApiErrorAsync(ct);
                ModelState.AddModelError(string.Empty, error.DisplayMessage);
            }
            catch (HttpRequestException ex)
            {
                logger.LogWarning(ex, "Dockerfile template request failed.");
                ModelState.AddModelError(string.Empty, "The Dockerfile template request could not be completed.");
            }
        }

        await OnGetAsync(ct);
        return Page();
    }
}
