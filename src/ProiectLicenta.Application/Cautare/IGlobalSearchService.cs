namespace ProiectLicenta.Application.Cautare;

/// <summary>Căutare live printre proiectele și taskurile la care userul curent are acces.</summary>
public interface IGlobalSearchService
{
    Task<List<RezultatCautareDto>> CautaAsync(string termen);
}
