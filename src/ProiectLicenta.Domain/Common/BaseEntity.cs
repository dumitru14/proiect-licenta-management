namespace ProiectLicenta.Domain.Common;

/// <summary>
/// Clasa de bază pentru toate entitățile de business.
/// Oferă câmpurile de audit, concurrency token și soft delete cerute de temă.
/// </summary>
public abstract class BaseEntity : ISoftDeletable
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? ModifiedBy { get; set; }

    /// <summary>Token de concurență optimistă (SQL Server rowversion).</summary>
    [System.ComponentModel.DataAnnotations.Timestamp]
    public byte[]? RowVersion { get; set; }

    /// <summary>Soft delete — rândul nu se șterge fizic din baza de date.</summary>
    public bool EsteSters { get; set; }
}
