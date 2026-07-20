using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Invitatii;

/// <summary>Rând din lista de invitații a tenantului curent (pagina TenantAdmin).</summary>
public class InvitationDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string NumeComplet { get; set; } = string.Empty;
    public string RolGlobal { get; set; } = string.Empty;
    public StatusInvitatie Status { get; set; }
    public DateTime DataExpirare { get; set; }
    public string Token { get; set; } = string.Empty;
    public string? ProiectNume { get; set; }
    public RolProiectTip? RolProiect { get; set; }
}
