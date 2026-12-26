using Portfolio.Application.Models;

namespace Portfolio.Application.Abstractions;

/// <summary>Reads everything the owner wrote, hidden items included, for a backup file.</summary>
public interface IContentBackup
{
    Task<ContentBackup> ReadAsync(CancellationToken ct = default);
}
