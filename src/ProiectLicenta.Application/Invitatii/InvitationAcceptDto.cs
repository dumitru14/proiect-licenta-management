namespace ProiectLicenta.Application.Invitatii;

/// <summary>Datele afișate pe pagina publică de acceptare a invitației, înainte de setarea parolei.</summary>
public class InvitationAcceptDto
{
    public string Email { get; set; } = string.Empty;
    public string NumeComplet { get; set; } = string.Empty;
    public string NumeTenant { get; set; } = string.Empty;
    public string RolGlobalEticheta { get; set; } = string.Empty;
    public string? ProiectNume { get; set; }
    public string? RolProiectEticheta { get; set; }
}
