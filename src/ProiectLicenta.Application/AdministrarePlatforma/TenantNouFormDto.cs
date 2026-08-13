using System.ComponentModel.DataAnnotations;

namespace ProiectLicenta.Application.AdministrarePlatforma;

/// <summary>Model de formular pt. înființarea unui tenant nou (pagina PlatformOwner).</summary>
public class TenantNouFormDto
{
    [Required(ErrorMessage = "Numele organizației e obligatoriu.")]
    [StringLength(200)]
    public string NumeOrganizatie { get; set; } = string.Empty;

    [Required(ErrorMessage = "Emailul e obligatoriu.")]
    [EmailAddress]
    public string EmailAdmin { get; set; } = string.Empty;

    [Required(ErrorMessage = "Prenumele e obligatoriu.")]
    [StringLength(100)]
    public string PrenumeAdmin { get; set; } = string.Empty;

    [Required(ErrorMessage = "Numele e obligatoriu.")]
    [StringLength(100)]
    public string NumeAdmin { get; set; } = string.Empty;
}
