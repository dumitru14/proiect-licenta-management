using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Costuri;

public class CheltuialaDto
{
    public Guid Id { get; set; }
    public string Descriere { get; set; } = string.Empty;
    public decimal Suma { get; set; }
    public DateTime DataCheltuiala { get; set; }
    public CategorieCheltuiala Categorie { get; set; }
    public Guid? TaskItemId { get; set; }
    public string? TaskItemTitlu { get; set; }
}
