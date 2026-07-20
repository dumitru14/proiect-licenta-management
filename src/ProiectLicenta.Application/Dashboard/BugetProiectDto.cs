namespace ProiectLicenta.Application.Dashboard;

public class BugetProiectDto
{
    public Guid ProiectId { get; set; }
    public string ProiectNume { get; set; } = string.Empty;
    public decimal BugetPlanificat { get; set; }
    public decimal TotalCheltuit { get; set; }
}
