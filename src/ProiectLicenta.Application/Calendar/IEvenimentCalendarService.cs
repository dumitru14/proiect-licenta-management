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

    Task<Guid> CreateAsync(EvenimentCalendarFormDto dto);

    Task UpdateAsync(Guid evenimentId, EvenimentCalendarFormDto dto);

    Task DeleteAsync(Guid evenimentId);
}
