using Microsoft.Extensions.Options;

namespace HousingManagement.Services;

public class StorageOptions
{
    /// <summary>Folder na zdjęcia. Ścieżka względna (do katalogu aplikacji) albo bezwzględna, np. C:\HousingFiles.</summary>
    public string UploadPath { get; set; } = "Uploads";
    public int MaxFileSizeMb { get; set; } = 5;
    public int MaxFilesPerIncident { get; set; } = 5;
    public string[] AllowedExtensions { get; set; } = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
}

public interface IFileStorage
{
    StorageOptions Options { get; }
    string? Validate(IFormFile file);
    Task<string> SaveAsync(IFormFile file);
    Stream? Open(string storedFileName);
    void Delete(string storedFileName);
    string GetContentType(string fileName);
}

public class LocalFileStorage : IFileStorage
{
    private readonly string _root;
    public StorageOptions Options { get; }

    public LocalFileStorage(IOptions<StorageOptions> options, IWebHostEnvironment env)
    {
        Options = options.Value;
        var path = Options.UploadPath;
        _root = Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(env.ContentRootPath, path));
        Directory.CreateDirectory(_root);
    }

    public string? Validate(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!Options.AllowedExtensions.Contains(ext))
            return $"Plik „{file.FileName}”: niedozwolony format (dozwolone: {string.Join(", ", Options.AllowedExtensions)}).";
        if (file.Length == 0)
            return $"Plik „{file.FileName}” jest pusty.";
        if (file.Length > Options.MaxFileSizeMb * 1024L * 1024L)
            return $"Plik „{file.FileName}” przekracza limit {Options.MaxFileSizeMb} MB.";
        return null;
    }

    public async Task<string> SaveAsync(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var stored = $"{Guid.NewGuid():N}{ext}";
        await using var fs = File.Create(Path.Combine(_root, stored));
        await file.CopyToAsync(fs);
        return stored;
    }

    private string PathFor(string storedFileName) =>
        Path.Combine(_root, Path.GetFileName(storedFileName)); // GetFileName blokuje path traversal

    public Stream? Open(string storedFileName)
    {
        var p = PathFor(storedFileName);
        return File.Exists(p) ? File.OpenRead(p) : null;
    }

    public void Delete(string storedFileName)
    {
        var p = PathFor(storedFileName);
        if (File.Exists(p)) File.Delete(p);
    }

    public string GetContentType(string fileName) => Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        _ => "application/octet-stream"
    };
}
