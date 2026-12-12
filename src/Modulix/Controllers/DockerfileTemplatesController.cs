using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

using Modulix.Client.Models.Dtos;
using Modulix.Services.Interfaces;

namespace Modulix.Controllers;

/// <summary>
/// Manages reusable Dockerfile templates.
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/dockerfiles")]
public class DockerfileTemplatesController : ControllerBase
{
    /// <summary>
    /// The service used to manage Dockerfile templates.
    /// </summary>
    private readonly IDockerfileTemplateService _dockerfileTemplateService;

    /// <summary>
    /// Initializes a new instance of the <see cref="DockerfileTemplatesController"/> class.
    /// </summary>
    /// <param name="dockerfileTemplateService">The Dockerfile template service.</param>
    public DockerfileTemplatesController(IDockerfileTemplateService dockerfileTemplateService)
    {
        _dockerfileTemplateService = dockerfileTemplateService;
    }

    /// <summary>
    /// Creates a new Dockerfile template.
    /// </summary>
    /// <returns>The result of the creation operation.</returns>
    [HttpPost]
    [ProducesResponseType<DockerfileTemplateDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateDockerfileTemplate([FromForm] CreateDockerfileTemplateDto dto, CancellationToken ct)
    {
        var template = await _dockerfileTemplateService.CreateDockerfileTemplateAsync(dto, ct);
        return CreatedAtAction(nameof(GetDockerfileTemplateById), new { id = template.Id }, template);
    }

    /// <summary>
    /// Retrieves a list of Dockerfile templates.
    /// </summary>
    /// <returns>A list of Dockerfile templates.</returns>
    [HttpGet]
    [ProducesResponseType<IList<DockerfileTemplateDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDockerfileTemplates(CancellationToken ct)
    {
        return Ok(await _dockerfileTemplateService.GetAllDockerfileTemplatesAsync(ct));
    }

    /// <summary>
    /// Retrieves a specific Dockerfile template by its ID.
    /// </summary>
    /// <param name="id">The ID of the Dockerfile template.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The requested Dockerfile template.</returns>
    [HttpGet("{id:int}")]
    [ProducesResponseType<DockerfileTemplateDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDockerfileTemplateById(int id, CancellationToken ct)
    {
        return Ok(await _dockerfileTemplateService.GetDockerfileTemplateAsync(id, ct));
    }

    /// <summary>
    /// Retrieves the Dockerfile content of a template, including built-in templates.
    /// </summary>
    /// <param name="id">The ID of the Dockerfile template.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The raw Dockerfile with unrendered placeholders.</returns>
    [HttpGet("{id:int}/content")]
    [Produces("text/plain")]
    [ProducesResponseType<string>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDockerfileTemplateContent(int id, CancellationToken ct)
    {
        return Content(await _dockerfileTemplateService.ReadContentAsync(id, ct), "text/plain");
    }

    /// <summary>
    /// Updates a specific Dockerfile template by its ID.
    /// </summary>
    /// <param name="id">The ID of the Dockerfile template.</param>
    /// <param name="dto">The replacement metadata and, optionally, a replacement Dockerfile.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The result of the update operation.</returns>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateDockerfileTemplate(int id, [FromForm] UpdateDockerfileTemplateDto dto, CancellationToken ct)
    {
        await _dockerfileTemplateService.UpdateDockerfileTemplateAsync(id, dto, ct);
        return NoContent();
    }

    /// <summary>
    /// Deletes a specific Dockerfile template by its ID.
    /// </summary>
    /// <param name="id">The ID of the Dockerfile template.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The result of the deletion operation.</returns>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteDockerfileTemplate(int id, CancellationToken ct)
    {
        await _dockerfileTemplateService.DeleteDockerfileTemplateAsync(id, ct);
        return NoContent();
    }
}