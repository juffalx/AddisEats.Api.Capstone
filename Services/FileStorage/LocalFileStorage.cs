
using AddisEats.Api.Services.FileStorage;

public class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;

    public LocalFileStorage(IWebHostEnvironment environment)
    {
        // Move one folder backward and create the uploads folder.
        _rootPath = Path.GetFullPath(
            Path.Combine(environment.ContentRootPath, "..", "uploads")
        );

        Directory.CreateDirectory(_rootPath);
    }

    public async Task<string> SaveAsync(
        Stream content,
        string storedName,
        CancellationToken ct)
    {
        string fullPath = GetSafePath(storedName);

        await using var file = new FileStream(
            fullPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            useAsync: true
        );

        await content.CopyToAsync(file, ct);

        return storedName;
    }

    public Task<Stream?> OpenAsync(
        string storedName,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        string fullPath = GetSafePath(storedName);

        if (!File.Exists(fullPath))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            useAsync: true
        );

        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(
        string storedName,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        string fullPath = GetSafePath(storedName);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }
    public Task<IReadOnlyList<StoredFileInfo>> ListAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        IReadOnlyList<StoredFileInfo> files = new DirectoryInfo(_rootPath)
            .EnumerateFiles()
            .Select(f => new StoredFileInfo(f.Name, f.LastWriteTimeUtc))
            .ToList();

        return Task.FromResult(files);
    }
    private string GetSafePath(string storedName)
    {
        string fullPath = Path.GetFullPath(
            Path.Combine(_rootPath, storedName)
        );

        string rootWithSeparator =
            _rootPath + Path.DirectorySeparatorChar;

        StringComparison comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        if (!fullPath.StartsWith(rootWithSeparator, comparison))
        {
            throw new UnauthorizedAccessException(
                "Invalid file path."
            );
        }

        return fullPath;
    }
}
