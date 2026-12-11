using System.Buffers;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace GestorContactos.Services;

public sealed class LocalFileStorageService(
    IConfiguration configuration,
    IWebHostEnvironment environment) : IFileStorageService
{
    private static readonly Regex StoredFileNamePattern = new(
        @"\A[0-9a-f]{32}\.(jpg|png|webp)\z",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    public async Task<string> SaveAsync(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);

        var maximumSize = GetMaximumSizeBytes();
        if (file.Length <= 0 || file.Length > maximumSize)
        {
            throw new InvalidDataException(
                $"La foto debe tener un tamaño mayor que cero y no superar {GetMaximumSizeMegabytes()} MB.");
        }

        await using var input = file.OpenReadStream();
        var header = new byte[12];
        var headerLength = await ReadHeaderAsync(input, header, cancellationToken);
        var extension = GetValidatedExtension(header, headerLength);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var directory = GetStorageDirectory();
        Directory.CreateDirectory(directory);
        var destinationPath = Path.Combine(directory, fileName);

        var saved = false;
        try
        {
            await using var output = new FileStream(
                destinationPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true);

            await output.WriteAsync(header.AsMemory(0, headerLength), cancellationToken);
            await CopyWithSizeLimitAsync(
                input,
                output,
                headerLength,
                maximumSize,
                cancellationToken);
            saved = true;
        }
        finally
        {
            if (!saved)
            {
                File.Delete(destinationPath);
            }
        }

        return fileName;
    }

    public Task<Stream> OpenReadAsync(
        string fileName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidateStoredFileName(fileName);
        Stream stream = File.OpenRead(Path.Combine(GetStorageDirectory(), fileName));
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(
        string? fileName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (fileName is null)
        {
            return Task.CompletedTask;
        }

        ValidateStoredFileName(fileName);

        var fullPath = Path.Combine(GetStorageDirectory(), fileName);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private string GetStorageDirectory()
    {
        var configuredPath = configuration["UPLOAD_STORAGE_PATH"];
        var storagePath = string.IsNullOrWhiteSpace(configuredPath)
            ? Path.Combine("Storage", "Uploads")
            : configuredPath;
        var fullStoragePath = Path.GetFullPath(storagePath, environment.ContentRootPath);
        var webRootPath = Path.GetFullPath(
            environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"));
        var relativeToWebRoot = Path.GetRelativePath(webRootPath, fullStoragePath);

        if (!Path.IsPathRooted(relativeToWebRoot)
            && (relativeToWebRoot == "."
                || (!relativeToWebRoot.Equals("..", StringComparison.Ordinal)
                    && !relativeToWebRoot.StartsWith(
                        $"..{Path.DirectorySeparatorChar}",
                        StringComparison.Ordinal)
                    && !relativeToWebRoot.StartsWith(
                        $"..{Path.AltDirectorySeparatorChar}",
                        StringComparison.Ordinal))))
        {
            throw new InvalidOperationException(
                "La ruta de almacenamiento de fotos debe estar fuera de wwwroot.");
        }

        return fullStoragePath;
    }

    private long GetMaximumSizeBytes()
    {
        var megabytes = GetMaximumSizeMegabytes();
        return checked((long)megabytes * 1024 * 1024);
    }

    private int GetMaximumSizeMegabytes()
    {
        return int.TryParse(configuration["UPLOAD_MAX_SIZE_MB"], out var megabytes)
            && megabytes > 0
                ? megabytes
                : 2;
    }

    private static async Task<int> ReadHeaderAsync(
        Stream input,
        byte[] header,
        CancellationToken cancellationToken)
    {
        var bytesRead = 0;
        while (bytesRead < header.Length)
        {
            var read = await input.ReadAsync(
                header.AsMemory(bytesRead, header.Length - bytesRead),
                cancellationToken);
            if (read == 0)
            {
                break;
            }

            bytesRead += read;
        }

        return bytesRead;
    }

    private static string GetValidatedExtension(byte[] header, int headerLength)
    {
        if (headerLength >= 3
            && header[0] == 0xFF
            && header[1] == 0xD8
            && header[2] == 0xFF)
        {
            return ".jpg";
        }

        if (headerLength >= 8
            && header.AsSpan(0, 8).SequenceEqual(
                new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return ".png";
        }

        if (headerLength >= 12
            && header.AsSpan(0, 4).SequenceEqual("RIFF"u8)
            && header.AsSpan(8, 4).SequenceEqual("WEBP"u8))
        {
            return ".webp";
        }

        throw new InvalidDataException(
            "El archivo debe ser una imagen JPEG, PNG o WebP válida.");
    }

    private static async Task CopyWithSizeLimitAsync(
        Stream input,
        Stream output,
        int initialBytes,
        long maximumSize,
        CancellationToken cancellationToken)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(81920);
        try
        {
            var totalBytes = initialBytes;
            int bytesRead;
            while ((bytesRead = await input.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
            {
                totalBytes += bytesRead;
                if (totalBytes > maximumSize)
                {
                    throw new InvalidDataException("La foto supera el tamaño máximo permitido.");
                }

                await output.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static void ValidateStoredFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)
            || fileName.Contains("..", StringComparison.Ordinal)
            || fileName.Contains('/', StringComparison.Ordinal)
            || fileName.Contains('\\', StringComparison.Ordinal)
            || !StoredFileNamePattern.IsMatch(fileName))
        {
            throw new ArgumentException("El nombre de archivo no es válido.", nameof(fileName));
        }
    }
}
