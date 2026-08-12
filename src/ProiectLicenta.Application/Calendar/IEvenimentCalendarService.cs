using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Calendar;

/// <summary>Vezi nota din IProiectService: TenantId/UserId curent se citesc intern, nu se pasează.</summary>
public interface IEvenimentCalendarService
{
    /// <summary>
    /// Evenimentele vizibile userului curent (tenant-wide, adică fără proiect asociat, plus
    /// cele din proiectele la care are acces) care se suprapun cu intervalul dat.
    /// </summary>
    Task<List<EvenimentCalendarDto>> GetEvenimenteAsync(DateTime intervalInceput, DateTime intervalSfarsit);

    Task<EvenimentCalendarDto?> GetByIdAsync(Guid evenimentId);

    /// <summary>
    /// Dacă dto.Recurenta != NuSeRepeta, generează efectiv toate instanțele din serie
    /// (fiecare un rând normal, cu același GrupRecurentaId) — nu doar prima. Id-ul întors
    /// e al primei instanțe create. Eroare dacă lipsește data de sfârșit a recurenței sau
    /// dacă seria ar genera prea multe instanțe.
    /// </summary>
    Task<(Guid? Id, string? Eroare)> CreateAsync(EvenimentCalendarFormDto dto);

    /// <summary>
    /// Portiune contează doar dacă evenimentul face parte dintr-o serie recurentă
    /// (EsteRecurent): DoarAcesta modifică un singur rând; AcestaSiViitoarele aplică
    /// aceleași câmpuri de conținut (nu și data) tuturor instanțelor viitoare din serie.
    /// </summary>
    Task UpdateAsync(Guid evenimentId, EvenimentCalendarFormDto dto, PortiuneRecurenta portiune = PortiuneRecurenta.DoarAcesta);

    /// <summary>Vezi nota de la UpdateAsync — aceeași semantică pt. portiune.</summary>
    Task DeleteAsync(Guid evenimentId, PortiuneRecurenta portiune = PortiuneRecurenta.DoarAcesta);
}
