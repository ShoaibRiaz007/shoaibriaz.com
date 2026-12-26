using Portfolio.Application.Models;

namespace Portfolio.Application.Abstractions;

public interface IContentBackup
{
    /// <summary>Reads everything the owner wrote, hidden items included, for a backup file.</summary>
    Task<ContentBackup> ReadAsync(CancellationToken ct = default);

    /// <summary>Replaces all content with the backup's, or changes nothing. Returns what is wrong with the backup,
    /// or null when it was restored.</summary>
    Task<string?> RestoreAsync(ContentBackup backup, CancellationToken ct = default);
}
