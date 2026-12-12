using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Modulix.Client;
using Modulix.Client.Models.Dtos;
using Modulix.Web.Extensions;
using Modulix.Web.Models;

namespace Modulix.Web.Pages.DockerfileTemplates;

public sealed class IndexModel(IModulixApi api, ILogger<IndexModel> logger) : PageModel
{
    public const string CreateDialogId = "template-create-dialog";

    public IReadOnlyList<DockerfileTemplateDto> Templates { get; private set; } = [];
    public bool ListLoaded { get; private set; }
    public string? LoadError { get; private set; }

    /// <summary>The dialog that is reopened to show <see cref="ActionError"/>.</summary>
    public string? ActiveDialogId { get; private set; }
    public TemplateActionError? ActionError { get; private set; }
    public CreateDockerfileTemplateDto? CreateInput { get; private set; }
    public UpdateDockerfileTemplateDto? UpdateInput { get; private set; }

    public static string EditDialogId(int id) => $"template-edit-{id}";
    public static string DeleteDialogId(int id) => $"template-delete-{id}";

    public async Task OnGetAsync(CancellationToken ct)
    {
        try
        {
            using var response = await api.DockerfileTemplate.GetDockerfileTemplatesAsync(ct);
            if (!response.IsSuccessStatusCode)
            {
                LoadError = Message(await response.ReadApiErrorAsync(ct));
                return;
            }

            Templates = await response.Content.ReadFromJsonAsync<List<DockerfileTemplateDto>>(ct)
                ?? throw new JsonException("The API returned an empty template list.");
            ListLoaded = true;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            logger.LogWarning(ex, "Could not load Dockerfile templates.");
            LoadError = "Dockerfile templates could not be loaded.";
        }
    }

    public async Task<IActionResult> OnGetContentAsync(int id, CancellationToken ct)
    {
        try
        {
            using var response = await api.DockerfileTemplate.GetDockerfileTemplateContentAsync(id, ct);
            if (!response.IsSuccessStatusCode)
                return StatusCode((int)response.StatusCode, Message(await response.ReadApiErrorAsync(ct)));

            return Content(await response.Content.ReadAsStringAsync(ct), "text/plain");
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Could not load Dockerfile template {TemplateId}.", id);
            return StatusCode(StatusCodes.Status502BadGateway, "The Dockerfile could not be loaded.");
        }
    }

    public Task<IActionResult> OnPostCreateAsync([FromForm] CreateDockerfileTemplateDto input, CancellationToken ct)
    {
        CreateInput = input;
        return SendAsync(
            () => api.DockerfileTemplate.CreateDockerfileTemplateAsync(input, ct),
            CreateDialogId,
            new ToastMessage("Template created", $"{input.FileName?.Trim()} is available for module uploads."),
            ct);
    }

    public Task<IActionResult> OnPostUpdateAsync(int id, [FromForm] UpdateDockerfileTemplateDto input, CancellationToken ct)
    {
        UpdateInput = input;
        return SendAsync(
            () => api.DockerfileTemplate.UpdateDockerfileTemplateAsync(id, input, ct),
            EditDialogId(id),
            new ToastMessage("Template updated", $"{input.FileName?.Trim()} was saved."),
            ct);
    }

    public Task<IActionResult> OnPostDeleteAsync(int id, string? name, CancellationToken ct)
        => SendAsync(
            () => api.DockerfileTemplate.DeleteDockerfileTemplateAsync(id, ct),
            DeleteDialogId(id),
            new ToastMessage("Template deleted", string.IsNullOrWhiteSpace(name) ? null : $"{name} was deleted."),
            ct);

    private async Task<IActionResult> SendAsync(
        Func<Task<HttpResponseMessage>> send, string dialogId, ToastMessage successToast, CancellationToken ct)
    {
        ActiveDialogId = dialogId;
        if (!ModelState.IsValid)
        {
            var messages = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
            ActionError = new TemplateActionError("Invalid input", string.Join(Environment.NewLine, messages), StatusCodes.Status400BadRequest);
        }
        else
        {
            try
            {
                using var response = await send();
                if (response.IsSuccessStatusCode)
                {
                    TempData.AddToast(successToast);
                    return RedirectToPage();
                }

                var error = await response.ReadApiErrorAsync(ct);
                ActionError = new TemplateActionError(error.Title, Message(error), error.StatusCode);
            }
            catch (HttpRequestException ex)
            {
                logger.LogWarning(ex, "Dockerfile template request failed.");
                ActionError = new TemplateActionError("Request failed", "The Dockerfile template request could not be completed.", null);
            }
        }

        await OnGetAsync(ct);
        return Page();
    }

    private static string Message(ApiError error)
    {
        if (error.FieldErrors.Count > 0)
            return string.Join(Environment.NewLine, error.FieldErrors.Values.SelectMany(messages => messages));

        return string.IsNullOrWhiteSpace(error.Detail) ? error.Title : error.Detail;
    }
}

/// <summary>An error shown inside the dialog that triggered the failed request.</summary>
public sealed record TemplateActionError(string Title, string Description, int? StatusCode);
