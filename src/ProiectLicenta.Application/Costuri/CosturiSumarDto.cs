namespace ProiectLicenta.Application.Costuri;

/// <summary>Sumar cost/buget pentru un proiect — afișat ca dashboard mic pe pagina de Costuri.</summary>
public class CosturiSumarDto
{
    public decimal BugetPlanificat { get; set; }
    public decimal TotalCheltuit { get; set; }
    public decimal TotalEstimatResurse { get; set; }

    public decimal RestDisponibil => BugetPlanificat - TotalCheltuit;
}
