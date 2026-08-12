using System.ComponentModel.DataAnnotations;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Invitatii;

/// <summary>
/// Model de formular pt. invitația trimisă de Owner-ul unui proiect, direct din pagina
/// proiectului — spre deosebire de InvitationFormDto (fluxul TenantAdmin din /invitatii),
/// aici rolul pe proiect e obligatoriu (nu opțional) și nu există câmp de Rol global:
/// invitatul primește mereu rolul global cel mai puțin privilegiat (RoluriGlobale.TeamMember),
/// atribuit intern de InvitationService — Owner-ul de proiect nu poate acorda roluri
/// globale (TenantAdmin/ProjectManager), doar rolul pe propriul proiect.
/// </summary>
public class InvitationProiectFormDto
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

    [Required(ErrorMessage = "Rolul pe proiect e obligatoriu.")]
    public RolProiectTip RolProiect { get; set; } = RolProiectTip.Viewer;
}
