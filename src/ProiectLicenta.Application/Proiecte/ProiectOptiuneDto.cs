namespace ProiectLicenta.Application.Proiecte;

/// <summary>Variantă minimală de proiect, pt. dropdown-uri (ex: atribuire rol per-proiect la invitație).</summary>
public class ProiectOptiuneDto
{
    public Guid Id { get; set; }
    public string Nume { get; set; } = string.Empty;
}
