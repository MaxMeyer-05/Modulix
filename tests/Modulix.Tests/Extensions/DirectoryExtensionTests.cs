using System.IO.Compression;
using System.Text;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Modulix.Docker.Models;
using Modulix.Services.Storage;
using Modulix.Settings;

namespace Modulix.Tests.Services.Storage;

[Trait("Category", "Services")]
[Trait("SubCategory", "ModuleStorageService")]
public class ModuleStorageServiceTests : IDisposable
{
    private readonly string _testRootDirectory = Path.Combine(Path.GetTempPath(), "Modulix_Directory_Tests_" + Guid.NewGuid().ToString("N"));
    private readonly ModuleSettings _options;
    private readonly string _moduleStoragePath;
    private readonly ModuleStorageService _sut;

    #region Setup & Teardown

    public ModuleStorageServiceTests()
    {
        Directory.CreateDirectory(_testRootDirectory);
        _options = new ModuleSettings();
        _moduleStoragePath = Path.Combine(_testRootDirectory, "modules");
        var storage = new StorageService(
            Options.Create(new StorageSettings { StorageBasePath = _testRootDirectory }),
            NullLogger<StorageService>.Instance);
        _sut = new ModuleStorageService(NullLogger<ModuleStorageService>.Instance, Options.Create(_options), storage);
    }

    public void Dispose()
    {
        Directory.Delete(_testRootDirectory, recursive: true);
        GC.SuppressFinalize(this);
    }

    #endregion

    #region ValidateModuleArchive Tests

    [Theory]
    [InlineData(2, 4, true)]
    [InlineData(1, 4, false)]
    [InlineData(2, 3, false)]
    public void ValidateModuleArchive_ConfiguredLimits_AcceptsExactBoundaryAndRejectsExcess(
        int maximumEntries, long maximumBytes, bool valid)
    {
        _options.MaximumArchiveEntryCount = maximumEntries;
        _options.MaximumArchiveUncompressedBytes = maximumBytes;
        var archivePath = Path.Combine(_testRootDirectory, "module.zip");
        using (var contents = CreateArchive(("first.dll", "ab"), ("nested/second.json", "cd")))
        using (var file = File.Create(archivePath))
            contents.CopyTo(file);

        if (valid)
            _sut.ValidateModuleArchive(archivePath);
        else
            Assert.Throws<InvalidOperationException>(() => _sut.ValidateModuleArchive(archivePath));

        Assert.True(File.Exists(archivePath));
    }

    #endregion

    #region CreateModuleTargetPath Tests

    [Fact]
    public async Task CreateModuleTargetPathAsync_ArchiveCannotSupplyTemplateSnapshot()
    {
        var moduleId = Guid.NewGuid();
        using var contents = CreateArchive((ModuleDockerfileTemplate.SnapshotFileName, "FROM alpine"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreateModuleTargetPathAsync(moduleId, "v1", CreateFormFile(contents)));

        Assert.False(Directory.Exists(Path.Combine(_moduleStoragePath, moduleId.ToString(), "versions", "v1")));
    }

    [Fact]
    public async Task CreateModuleTargetPathAsync_ValidArchive_ExtractsContentsAndReplacesOnlyTargetModule()
    {
        var moduleId = Guid.NewGuid();
        var targetPath = Path.Combine(_moduleStoragePath, moduleId.ToString(), "versions", "v1.0.0");
        Directory.CreateDirectory(targetPath);
        await File.WriteAllTextAsync(Path.Combine(targetPath, "obsolete.dll"), "old");
        var otherModulePath = Path.Combine(_moduleStoragePath, Guid.NewGuid().ToString(), "versions", "v1.0.0");
        Directory.CreateDirectory(otherModulePath);
        var otherModuleFile = Path.Combine(otherModulePath, "keep.dll");
        await File.WriteAllTextAsync(otherModuleFile, "keep");
        using var contents = CreateArchive(("module.dll", "assembly"), ("config/settings.json", "configuration"));

        var result = await _sut.CreateModuleTargetPathAsync(moduleId, "v1.0.0", CreateFormFile(contents, "MODULE.ZIP"));

        Assert.Equal(targetPath, result);
        Assert.Equal("assembly", await File.ReadAllTextAsync(Path.Combine(result, "module.dll")));
        Assert.Equal("configuration", await File.ReadAllTextAsync(Path.Combine(result, "config/settings.json")));
        Assert.False(File.Exists(Path.Combine(result, "obsolete.dll")));
        Assert.Equal("keep", await File.ReadAllTextAsync(otherModuleFile));
        Assert.True(Directory.Exists(_sut.GetModuleDataDirectoryPath(moduleId)));
    }

    [Fact]
    public async Task EnsureAndDeleteModuleDataDirectory_PreservesDataAcrossVersionsAndDeletesOnCleanup()
    {
        var moduleId = Guid.NewGuid();
        var dataDir = _sut.EnsureModuleDataDirectory(moduleId);
        Assert.Equal(Path.Combine(_moduleStoragePath, moduleId.ToString(), "data"), dataDir);
        var dbFile = Path.Combine(dataDir, "app.db");
        await File.WriteAllTextAsync(dbFile, "persistent-sqlite-data");

        using var v1Archive = CreateArchive(("module.dll", "v1"));
        await _sut.CreateModuleTargetPathAsync(moduleId, "v1.0.0", CreateFormFile(v1Archive));
        using var v2Archive = CreateArchive(("module.dll", "v2"));
        await _sut.CreateModuleTargetPathAsync(moduleId, "v1.1.0", CreateFormFile(v2Archive));

        Assert.True(File.Exists(dbFile));
        Assert.Equal("persistent-sqlite-data", await File.ReadAllTextAsync(dbFile));

        _sut.DeleteModuleDataDirectory(moduleId);
        Assert.False(Directory.Exists(dataDir));
    }

    [Theory]
    [InlineData("module.zip", "")]
    [InlineData("module.dll", "not a zip")]
    public async Task CreateModuleTargetPathAsync_InvalidUpload_PreservesExistingDirectory(string fileName, string payload)
    {
        var moduleId = Guid.NewGuid();
        var targetPath = Path.Combine(_moduleStoragePath, moduleId.ToString(), "versions", "v1.0.0");
        Directory.CreateDirectory(targetPath);
        var existingFile = Path.Combine(targetPath, "keep.dll");
        await File.WriteAllTextAsync(existingFile, "keep");
        using var contents = new MemoryStream(Encoding.UTF8.GetBytes(payload));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreateModuleTargetPathAsync(moduleId, "v1.0.0", CreateFormFile(contents, fileName)));

        Assert.Equal("keep", await File.ReadAllTextAsync(existingFile));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("..")]
    [InlineData("../outside")]
    [InlineData("nested/version")]
    [InlineData("nested\\version")]
    public async Task CreateModuleTargetPathAsync_InvalidVersion_RejectsWithoutCreatingModuleStorage(string version)
    {
        var moduleId = Guid.NewGuid();
        using var contents = CreateArchive(("module.dll", "assembly"));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreateModuleTargetPathAsync(moduleId, version, CreateFormFile(contents)));

        Assert.False(Directory.Exists(Path.Combine(_moduleStoragePath, moduleId.ToString())));
        Assert.False(File.Exists(Path.Combine(_testRootDirectory, "outside", "module.dll")));
    }

    [Fact]
    public async Task CreateModuleTargetPathAsync_StoragePathIsFile_PropagatesFailureAndPreservesExistingFile()
    {
        await File.WriteAllTextAsync(_moduleStoragePath, "existing file");
        var moduleId = Guid.NewGuid();
        using var contents = CreateArchive(("module.dll", "assembly"));

        await Assert.ThrowsAnyAsync<IOException>(() =>
            _sut.CreateModuleTargetPathAsync(moduleId, "v1.0.0", CreateFormFile(contents)));

        Assert.Equal("existing file", await File.ReadAllTextAsync(_moduleStoragePath));
        Assert.False(Directory.Exists(Path.Combine(_moduleStoragePath, moduleId.ToString())));
    }

    [Fact]
    public async Task CreateModuleTargetPathAsync_CorruptArchive_RemovesIncompleteTarget()
    {
        var moduleId = Guid.NewGuid();
        using var contents = new MemoryStream(Encoding.UTF8.GetBytes("not a zip"));

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            _sut.CreateModuleTargetPathAsync(moduleId, "v1.0.0", CreateFormFile(contents)));

        Assert.False(Directory.Exists(Path.Combine(_moduleStoragePath, moduleId.ToString())));
    }

    [Fact]
    public async Task CreateModuleTargetPathAsync_ArchiveExceedsLimit_DoesNotLeaveExtractedFiles()
    {
        _options.MaximumArchiveUncompressedBytes = 3;
        var moduleId = Guid.NewGuid();
        using var contents = CreateArchive(("module.dll", "four"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _sut.CreateModuleTargetPathAsync(moduleId, "v1.0.0", CreateFormFile(contents)));

        Assert.False(Directory.Exists(Path.Combine(_moduleStoragePath, moduleId.ToString())));
    }

    [Fact]
    public async Task CreateModuleTargetPathAsync_BackslashSeparatedEntries_ExtractsNestedDirectories()
    {
        var moduleId = Guid.NewGuid();
        using var contents = CreateArchive(
            ("runtimes\\linux-x64\\", ""),
            ("runtimes\\linux-x64\\native\\libe_sqlite3.so", "native-binary"));

        var result = await _sut.CreateModuleTargetPathAsync(moduleId, "v1.0.0", CreateFormFile(contents));

        var expectedFilePath = Path.Combine(result, "runtimes", "linux-x64", "native", "libe_sqlite3.so");
        Assert.True(File.Exists(expectedFilePath));
        Assert.Equal("native-binary", await File.ReadAllTextAsync(expectedFilePath));
    }

    [Theory]
    [InlineData("../escaped.dll")]
    [InlineData("..\\escaped.dll")]
    [InlineData("nested/../../escaped.dll")]
    [InlineData("nested\\..\\..\\escaped.dll")]
    public async Task CreateModuleTargetPathAsync_PathTraversal_DoesNotWriteOutsideTargetAndCleansPartialExtraction(string entryName)
    {
        var moduleId = Guid.NewGuid();
        using var contents = CreateArchive(("valid.dll", "valid"), (entryName, "malicious"));

        await Assert.ThrowsAsync<IOException>(() =>
            _sut.CreateModuleTargetPathAsync(moduleId, "v1.0.0", CreateFormFile(contents)));

        Assert.False(File.Exists(Path.Combine(_moduleStoragePath, "escaped.dll")));
        Assert.False(Directory.Exists(Path.Combine(_moduleStoragePath, moduleId.ToString())));
    }

    [Fact]
    public async Task CreateModuleTargetPathAsync_CancelledUpload_RemovesIncompleteTarget()
    {
        var moduleId = Guid.NewGuid();
        using var contents = CreateArchive(("module.dll", "assembly"));
        var cancellationToken = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _sut.CreateModuleTargetPathAsync(moduleId, "v1.0.0", CreateFormFile(contents), cancellationToken));

        Assert.False(Directory.Exists(Path.Combine(_moduleStoragePath, moduleId.ToString())));
    }

    #endregion

    #region Cleanup Tests

    [Fact]
    public void DeleteDirectory_NestedOrMissingDirectory_IsIdempotentAndPreservesSiblingDirectories()
    {
        var targetPath = Path.Combine(_moduleStoragePath, "module", "versions", "v1.0.0");
        Directory.CreateDirectory(Path.Combine(targetPath, "nested"));
        File.WriteAllText(Path.Combine(targetPath, "nested", "module.dll"), "module");
        var siblingPath = Path.Combine(_moduleStoragePath, "another-module");
        Directory.CreateDirectory(siblingPath);

        _sut.DeleteDirectory(targetPath, Guid.NewGuid());
        _sut.DeleteDirectory(targetPath, Guid.NewGuid());

        Assert.False(Directory.Exists(targetPath));
        Assert.True(Directory.Exists(siblingPath));
    }

    #endregion

    #region Helper Methods

    private static FormFile CreateFormFile(Stream contents, string fileName = "module.zip") =>
        new(contents, 0, contents.Length, "ModuleFile", fileName);

    private static MemoryStream CreateArchive(params (string Name, string Contents)[] entries)
    {
        var contents = new MemoryStream();
        using (var archive = new ZipArchive(contents, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var entry in entries)
            {
                using var writer = new StreamWriter(archive.CreateEntry(entry.Name).Open(), new UTF8Encoding(false));
                writer.Write(entry.Contents);
            }
        }
        contents.Position = 0;
        return contents;
    }

    #endregion
}