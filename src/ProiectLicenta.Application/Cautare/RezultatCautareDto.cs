namespace ProiectLicenta.Application.Cautare;

/// <summary>Un rând din rezultatele căutării globale — fie un proiect, fie un task.</summary>
public class RezultatCautareDto
{
    /// <summary>"proiect" sau "task".</summary>
    public string Tip { get; set; } = string.Empty;

    public Guid Id { get; set; }
    public string Titlu { get; set; } = string.Empty;

    /// <summary>Null pentru un rezultat de tip proiect; setat pentru un task (proiectul-părinte).</summary>
    public Guid? ProiectId { get; set; }
    public string? ProiectNume { get; set; }
}
