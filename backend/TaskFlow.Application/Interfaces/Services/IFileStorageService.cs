using System;

namespace TaskFlow.Application.Interfaces.Services;

public interface IFileStorageService{
    Task<string> SaveAsync(Stream fileStream,string extension,
        CancellationToken cancellationToken);

    Task<Stream> OpenReadAsync( string storedFileName,CancellationToken cancellationToken);

    Task DeleteAsync(string storedFileName, CancellationToken cancellationToken);

}
