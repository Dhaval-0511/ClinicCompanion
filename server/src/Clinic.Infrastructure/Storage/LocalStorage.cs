using Clinic.Application;
namespace Clinic.Infrastructure;

public sealed class LocalStorage(string root) : IFileStorage
{
    private string FilePath(Guid key) => Path.Combine(root, key.ToString("N"));
    public async Task Save(Guid key, Stream source, CancellationToken ct)
    {
        Directory.CreateDirectory(root);
        await using var file = new FileStream(FilePath(key), FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
        await source.CopyToAsync(file, ct);
    }
    public bool Exists(Guid key) => File.Exists(FilePath(key));
    public Stream Open(Guid key) => Exists(key) ? File.OpenRead(FilePath(key)) : throw Fault.Missing();
    public void Discard(Guid key) => File.Delete(FilePath(key));
}