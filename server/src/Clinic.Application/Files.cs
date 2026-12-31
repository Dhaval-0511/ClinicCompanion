namespace Clinic.Application;

public sealed record RecordInput(string? Diagnosis, string? Notes);
public interface IFileStorage
{
    Task Save(Guid key, Stream source, CancellationToken ct);
    Stream Open(Guid key);
    bool Exists(Guid key);
    void Discard(Guid key);
}
public static class FilePolicy
{
    public const int Limit = 5242880;
    public static void Validate(string name, string mime, long size, ReadOnlySpan<byte> header)
    {
        if (size > Limit)
            throw new Fault(413, "Files must be at most 5 MB");
        var allowed = (Path.GetExtension(name).ToLowerInvariant(), mime) switch
        {
            (".png", "image/png") => header.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            (".jpg" or ".jpeg", "image/jpeg") => header.StartsWith(new byte[] { 255, 216, 255 }),
            (".pdf", "application/pdf") => header.StartsWith("%PDF-"u8),
            _ => false
        };
        if (!allowed || size == 0 || name.Length > 255 || name.Any(char.IsControl) || name.Contains('/') || name.Contains('\\'))
            throw new Fault(415, "Expected a PDF, JPG or PNG matching its extension");
    }
}