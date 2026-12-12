using Microsoft.EntityFrameworkCore;

using Modulix.Client.Models.Dtos;

using Modulix.Mappers;
using Modulix.Database.DbContexts;
using Modulix.Docker.Models;

using Modulix.Services.Interfaces;
using Modulix.Services.Storage.Interfaces;

namespace Modulix.Services;

/// <inheritdoc cref="IDockerfileTemplateService" />
public class DockerfileTemplateService : IDockerfileTemplateService
{
    private const int DefaultTemplateId = -1;
    private const int SqliteTemplateId = -2;

    private static DockerfileTemplateDto? GetBuiltIn(int id) => id switch
    {
        DefaultTemplateId => new() { Id = id, FileName = ".NET 10 Default", IsBuiltIn = true },
        SqliteTemplateId => new()
        {
            Id = id, FileName = ".NET 10 with SQLite Directory",
            Description = "Includes the SQLite runtime library; store databases under /app/data.",
            IsBuiltIn = true
        },
        _ => null
    };

    private static void EnsureCustom(int id)
    {
        if (GetBuiltIn(id) is not null)
            throw new InvalidOperationException("Built-in Dockerfile templates cannot be changed.");
    }

    /// <summary>
    /// The logger.
    /// </summary>
    private readonly ILogger<DockerfileTemplateService> _logger;

    /// <summary>
    /// The server context.
    /// </summary>
    private readonly ServerContext _serverContext;

    /// <summary>
    /// The storage service for Dockerfile templates.
    /// </summary>
    private readonly IDockerfileTemplateStorageService _templateStorage;

    /// <summary>
    /// Initializes a new instance of the <see cref="DockerfileTemplateService"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="serverContext">The server context.</param>
    /// <param name="templateStorage">The Dockerfile template storage service.</param>
    public DockerfileTemplateService(
        ILogger<DockerfileTemplateService> logger, 
        ServerContext serverContext,
        IDockerfileTemplateStorageService templateStorage)
    {
        _logger = logger;
        _serverContext = serverContext;
        _templateStorage = templateStorage;
    }

    /// <inheritdoc />
    public async Task<DockerfileTemplateDto> CreateDockerfileTemplateAsync(CreateDockerfileTemplateDto createDockerfileTemplateDto, CancellationToken ct = default)
    {
        var entity = createDockerfileTemplateDto.ToEntity();

        entity.StoragePath = await _templateStorage.SaveAsync(createDockerfileTemplateDto.Content, ct);
        _serverContext.DockerfileTemplates.Add(entity);
        try
        {
            await _serverContext.SaveChangesAsync(ct);
        }
        catch
        {
            _serverContext.DockerfileTemplates.Remove(entity);
            _templateStorage.Delete(entity.StoragePath);
            throw;
        }
        _logger.LogInformation("Created new Dockerfile template with ID {Id} in the database.", entity.Id);
        return entity.ToDto();
    }

    /// <inheritdoc />
    public async Task DeleteDockerfileTemplateAsync(int id, CancellationToken ct = default)
    {
        EnsureCustom(id);
        var entity = await _serverContext.DockerfileTemplates.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Dockerfile template with ID {id} not found.");

        _serverContext.DockerfileTemplates.Remove(entity);
        try
        {
            await _serverContext.SaveChangesAsync(ct);
        }
        catch
        {
            _serverContext.Entry(entity).State = EntityState.Unchanged;
            throw;
        }

        _templateStorage.Delete(entity.StoragePath);
        _logger.LogInformation("Deleted Dockerfile template with ID {Id} from the storage and database.", id);
    }

    /// <inheritdoc />
    public async Task<IList<DockerfileTemplateDto>> GetAllDockerfileTemplatesAsync(CancellationToken ct = default)
    {
        var entities = await _serverContext.DockerfileTemplates.AsNoTracking().OrderBy(e => e.FileName).ThenBy(e => e.Id).ToListAsync(ct);
        _logger.LogDebug("Retrieved {Count} Dockerfile templates from the database.", entities.Count);
        return [GetBuiltIn(DefaultTemplateId)!, GetBuiltIn(SqliteTemplateId)!, .. entities.Select(entity => entity.ToDto())];
    }

    /// <inheritdoc />
    public async Task<DockerfileTemplateDto> GetDockerfileTemplateAsync(int id, CancellationToken ct = default)
    {
        if (GetBuiltIn(id) is { } builtIn)
            return builtIn;

        var entity = await _serverContext.DockerfileTemplates.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Dockerfile template with ID {id} not found.");

        _logger.LogDebug("Retrieved Dockerfile template with ID {Id} from the database.", id);

        return entity.ToDto();
    }

    /// <inheritdoc />
    public async Task<string> ReadContentAsync(int id, CancellationToken ct = default)
    {
        if (GetBuiltIn(id) is not null)
        {
            var fileName = id == SqliteTemplateId ? "Dockerfile.sqlite" : "Dockerfile";
            return await File.ReadAllTextAsync(ModuleDockerfileTemplate.GetResourcePath(fileName), ct);
        }

        var template = await GetDockerfileTemplateAsync(id, ct);
        return await _templateStorage.ReadAsync(template.StoragePath, ct);
    }

    /// <inheritdoc />
    public async Task UpdateDockerfileTemplateAsync(int id, UpdateDockerfileTemplateDto updateDockerfileTemplateDto, CancellationToken ct = default)
    {
        EnsureCustom(id);
        var entity = await _serverContext.DockerfileTemplates.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Dockerfile template with ID {id} not found.");

        var oldStoragePath = entity.StoragePath;
        var oldFileName = entity.FileName;
        var oldDescription = entity.Description;
        var oldUpdatedAt = entity.UpdatedAtUtc;
        var newStoragePath = await _templateStorage.SaveAsync(updateDockerfileTemplateDto.Content, ct);
        entity.FileName = updateDockerfileTemplateDto.FileName;
        entity.Description = updateDockerfileTemplateDto.Description;
        entity.StoragePath = newStoragePath;
        entity.UpdatedAtUtc = DateTime.UtcNow;
        try
        {
            await _serverContext.SaveChangesAsync(ct);
        }
        catch
        {
            entity.FileName = oldFileName;
            entity.Description = oldDescription;
            entity.StoragePath = oldStoragePath;
            entity.UpdatedAtUtc = oldUpdatedAt;
            _serverContext.Entry(entity).State = EntityState.Unchanged;
            _templateStorage.Delete(newStoragePath);
            throw;
        }

        _templateStorage.Delete(oldStoragePath);
        _logger.LogInformation("Updated Dockerfile template with ID {Id} in the database.", id);
    }
}