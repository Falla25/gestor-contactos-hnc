using System.Text;
using GestorContactos.Services;
using GestorContactos.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace GestorContactos.Tests;

public sealed class LocalFileStorageServiceTests : IDisposable
{
    private readonly string _rootPath;
    private readonly TestWebHostEnvironment _environment;

    public LocalFileStorageServiceTests()
    {
        _rootPath = Path.Combine(
            Path.GetTempPath(),
            $"gestor-file-tests-{Guid.NewGuid():N}");
        _environment = new TestWebHostEnvironment(_rootPath);
    }

    [Theory]
    [InlineData("image.png", ".png", new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })]
    [InlineData("image.jpg", ".jpg", new byte[] { 255, 216, 255, 0 })]
    public async Task SaveAsync_StoresValidImageWithGuidAndSafeExtension(
        string originalFileName,
        string expectedExtension,
        byte[] imageBytes)
    {
        var service = CreateService();
        using var stream = new MemoryStream(imageBytes);
        var file = new FormFile(stream, 0, imageBytes.Length, "file", originalFileName);

        var storedFileName = await service.SaveAsync(file);

        Assert.EndsWith(expectedExtension, storedFileName, StringComparison.Ordinal);
        Assert.Matches(
            $@"\A[0-9a-f]{{32}}{expectedExtension.Replace(".", @"\.")}\z",
            storedFileName);
        var storedPath = Path.Combine(StoragePath, storedFileName);
        Assert.True(File.Exists(storedPath));
        Assert.Equal(imageBytes, await File.ReadAllBytesAsync(storedPath));
    }

    [Fact]
    public async Task SaveAsync_RejectsTextRenamedAsImage()
    {
        var service = CreateService();
        var bytes = Encoding.UTF8.GetBytes("plain text, not an image");
        using var stream = new MemoryStream(bytes);
        var file = new FormFile(stream, 0, bytes.Length, "file", "falso.jpg");

        await Assert.ThrowsAsync<InvalidDataException>(() => service.SaveAsync(file));
        Assert.Empty(Directory.Exists(StoragePath)
            ? Directory.GetFiles(StoragePath)
            : []);
    }

    [Fact]
    public async Task SaveAsync_RejectsFileLargerThanConfiguredLimit()
    {
        var service = CreateService(maximumSizeMegabytes: "1");
        var bytes = new byte[1024 * 1024 + 1];
        bytes[0] = 0x89;
        bytes[1] = 0x50;
        bytes[2] = 0x4E;
        bytes[3] = 0x47;
        bytes[4] = 0x0D;
        bytes[5] = 0x0A;
        bytes[6] = 0x1A;
        bytes[7] = 0x0A;
        using var stream = new MemoryStream(bytes);
        var file = new FormFile(stream, 0, bytes.Length, "file", "big.png");

        await Assert.ThrowsAsync<InvalidDataException>(() => service.SaveAsync(file));
    }

    [Theory]
    [InlineData("../archivo.jpg")]
    [InlineData("sub/foto.png")]
    public async Task OpenReadAsync_RejectsPathTraversal(string fileName)
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentException>(() => service.OpenReadAsync(fileName));
    }

    [Theory]
    [InlineData("../archivo.jpg")]
    [InlineData("sub/foto.png")]
    public async Task DeleteAsync_RejectsPathTraversal(string fileName)
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentException>(() => service.DeleteAsync(fileName));
    }

    private string StoragePath => Path.Combine(_rootPath, "Storage", "Uploads");

    private LocalFileStorageService CreateService(string? maximumSizeMegabytes = null)
    {
        var settings = new Dictionary<string, string?>
        {
            ["UPLOAD_STORAGE_PATH"] = Path.Combine("Storage", "Uploads")
        };
        if (maximumSizeMegabytes is not null)
        {
            settings["UPLOAD_MAX_SIZE_MB"] = maximumSizeMegabytes;
        }

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
        return new LocalFileStorageService(configuration, _environment);
    }

    public void Dispose()
    {
        _environment.Dispose();
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, recursive: true);
        }
    }
}
