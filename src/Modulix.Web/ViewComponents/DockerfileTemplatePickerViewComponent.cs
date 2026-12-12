using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Modulix.Client;
using Modulix.Client.Models.Dtos;
using Modulix.Web.Extensions;

namespace Modulix.Web.ViewComponents;

public sealed class DockerfileTemplatePickerViewComponent(
    IModulixApi api, ILogger<DockerfileTemplatePickerViewComponent> logger) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(int? selectedId)
    {
        var ct = HttpContext.RequestAborted;
        try
        {
            using var response = await api.DockerfileTemplate.GetDockerfileTemplatesAsync(ct);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.ReadApiErrorAsync(ct);
                logger.LogWarning("Cannot load Dockerfile templates: HTTP {StatusCode}.", error.StatusCode);
                return View(new PickerModel([], selectedId, error.DisplayMessage));
            }

            var templates = await response.Content.ReadFromJsonAsync<List<DockerfileTemplateDto>>(ct)
                ?? throw new JsonException("The API returned an empty template list.");
            return View(new PickerModel(templates, selectedId, null));
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            logger.LogWarning(ex, "Cannot load Dockerfile templates.");
            return View(new PickerModel([], selectedId, "Dockerfile templates could not be loaded."));
        }
    }

    public sealed record PickerModel(IReadOnlyList<DockerfileTemplateDto> Templates, int? SelectedId, string? Error);
}
