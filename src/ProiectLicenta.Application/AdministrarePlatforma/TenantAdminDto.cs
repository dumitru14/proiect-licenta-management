namespace ProiectLicenta.Application.AdministrarePlatforma;

/// <summary>Un rând din listă la /admin/tenanti — un tenant, cu numărători agregate.</summary>
public class TenantAdminDto
{
    public Guid Id { get; set; }

    public string Nume { get; set; } = string.Empty;

    public DateTime DataCreare { get; set; }

    public bool EsteActiv { get; set; }

    public int NumarUtilizatori { get; set; }

    public int NumarProiecte { get; set; }
}
