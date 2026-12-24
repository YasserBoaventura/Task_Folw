using System;
using Microsoft.Extensions.Options;
using TaskFlow.Application.Interfaces.Services;
using TaskFlow.Application.Options;

namespace TaskFlow.Infrastructure.Storage;

public class LocalFileStorageService: IFileStorageService{ 
   private readonly string _storagePath;
    private readonly long _maxFileSize;

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf",
            ".png",
            ".jpg",
            ".jpeg"
        };

    public LocalFileStorageService(IOptions<AttachmentStorageOptions> options){
        var settings = options.Value;

        if (string.IsNullOrWhiteSpace(settings.StoragePath))
            throw new InvalidOperationException(
                "Attachment storage path is not configured.");

        if (settings.MaxFileSizeBytes <= 0)
            throw new InvalidOperationException(
                "Maximum attachment size must be greater than zero.");

        _storagePath = Path.GetFullPath(
            settings.StoragePath,
            Directory.GetCurrentDirectory());

        _maxFileSize = settings.MaxFileSizeBytes;

        Directory.CreateDirectory(_storagePath);
    }

    public async Task<string> SaveAsync(Stream fileStream,string extension,CancellationToken cancellationToken)
    {
        extension = extension.ToLowerInvariant();

        if (!AllowedExtensions.Contains(extension))
            throw new InvalidOperationException(
                "Extensão de ficheiro não permitida.");

        var storedFileName =
            $"{Guid.NewGuid():N}{extension}";

        var filePath = GetSafePath(storedFileName);

        try
        {
            await using var output = new FileStream(
                filePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                useAsync: true);

            var buffer = new byte[81920];
            long totalBytes = 0;

            int bytesRead;

            while ((bytesRead = await fileStream.ReadAsync(
                buffer.AsMemory(0, buffer.Length),
                cancellationToken)) > 0)
            {
                totalBytes += bytesRead;

                if (totalBytes > _maxFileSize){
                    throw new InvalidOperationException(
                        "O ficheiro ultrapassa o tamanho máximo permitido.");
                }

                await output.WriteAsync(
                    buffer.AsMemory(0, bytesRead),
                    cancellationToken);
            }

            if (totalBytes == 0)
                throw new InvalidOperationException(
                    "O ficheiro está vazio.");
        }
        catch(Exception e){
            if (File.Exists(filePath))
                File.Delete(filePath);
           Console.WriteLine(" erro"+e); 
            throw;
        }

        return storedFileName;
    }

    public Task<Stream> OpenReadAsync(string storedFileName,CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var filePath = GetSafePath(storedFileName);

        if (!File.Exists(filePath))
            throw new FileNotFoundException(
                "O ficheiro físico não foi encontrado.");

        Stream stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            useAsync: true);

        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string storedFileName,CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var filePath = GetSafePath(storedFileName);

        if (File.Exists(filePath))
            File.Delete(filePath);

        return Task.CompletedTask;
    }

    private string GetSafePath(string storedFileName)
    {
        var fileName = Path.GetFileName(storedFileName);

        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName != storedFileName)
        {
            throw new InvalidOperationException(
                "Nome de armazenamento inválido.");
        }

        var extension = Path.GetExtension(fileName);

        var identifier = Path.GetFileNameWithoutExtension(fileName);

        if (!AllowedExtensions.Contains(extension) ||
            !Guid.TryParseExact(identifier, "N", out _))
        {
            throw new InvalidOperationException(
                "Chave de armazenamento inválida.");
        }

        return Path.Combine(_storagePath, fileName);
    }

}
