using System.ComponentModel.DataAnnotations;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Invitatii;

/// <summary>Model de formular pt. crearea unei invitații (pagina TenantAdmin).</summary>
public class InvitationFormDto
{
    [Required(ErrorMessage = "Emailul e obligatoriu.")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Prenumele e obligatoriu.")]
    [StringLength(100)]
    public string Prenume { get; set; } = string.Empty;

    [Required(ErrorMessage = "Numele e obligatoriu.")]
    [StringLength(100)]
    public string Nume { get; set; } = string.Empty;

    [Required(ErrorMessage = "Rolul global e obligatoriu.")]
    public string RolGlobal { get; set; } = string.Empty;

    /// <summary>Opțional: atribuire directă de rol pe un proiect anume, aplicată la acceptare.</summary>
    public Guid? ProiectId { get; set; }

    public RolProiectTip? RolProiect { get; set; }
}
