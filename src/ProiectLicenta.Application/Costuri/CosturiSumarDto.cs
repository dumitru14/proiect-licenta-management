namespace ProiectLicenta.Application.Costuri;

/// <summary>Sumar cost/buget pentru un proiect — afișat ca dashboard mic pe pagina de Costuri.</summary>
public class CosturiSumarDto
{
    public decimal BugetPlanificat { get; set; }
    public decimal TotalCheltuit { get; set; }
    public decimal TotalEstimatResurse { get; set; }

    /// <summary>Suma TaskItem.OreEstimate pe toate taskurile proiectului — planul de ore.</summary>
    public decimal TotalOreEstimate { get; set; }

    /// <summary>Suma WorkLog.OreLucrate pe toate taskurile proiectului — realizatul.</summary>
    public decimal TotalOreLucrate { get; set; }

    public decimal RestDisponibil => BugetPlanificat - TotalCheltuit;
}
