namespace AddisEats.Api.Services.FileStorage;

public record StoredFileInfo(string Name, DateTime LastWriteUtc);

public interface IFileStorage
{
    Task<string> SaveAsync(Stream content, string storedName, CancellationToken ct);

    Task<Stream?> OpenAsync(string storedName, CancellationToken ct);

    Task DeleteAsync(string storedName, CancellationToken ct);

    Task<IReadOnlyList<StoredFileInfo>> ListAsync(CancellationToken ct);
}