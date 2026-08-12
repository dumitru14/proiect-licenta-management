using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Calendar;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Domain.Enums;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

public class EvenimentCalendarService : IEvenimentCalendarService
{
    /// <summary>Plafon de siguranță — o serie recurentă nu poate genera oricâte rânduri (evită
    /// o dată de sfârșit a recurenței introdusă greșit, la ani distanță).</summary>
    private const int MaxInstanteRecurenta = 366;

    private readonly AppDbContext _context;
    private readonly ICurrentUserContext _currentUserContext;

    public EvenimentCalendarService(AppDbContext context, ICurrentUserContext currentUserContext)
    {
        _context = context;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<EvenimentCalendarDto>> GetEvenimenteAsync(DateTime intervalInceput, DateTime intervalSfarsit)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var userId = _currentUserContext.UserId!.Value;

        // Vizibil = fără proiect (tenant-wide) SAU userul curent are un rol pe proiectul asociat.
        return await _context.EvenimenteCalendar
            .Where(e => e.DataInceput.Date <= intervalSfarsit.Date && e.DataSfarsit.Date >= intervalInceput.Date)
            .Where(e => e.ProiectId == null || e.Proiect!.RoluriProiect.Any(r => r.UtilizatorId == userId))
            .OrderBy(e => e.DataInceput)
            .Select(e => new EvenimentCalendarDto
            {
                Id = e.Id,
                ProiectId = e.ProiectId,
                ProiectNume = e.Proiect != null ? e.Proiect.Nume : null,
                Titlu = e.Titlu,
                Descriere = e.Descriere,
                DataInceput = e.DataInceput,
                DataSfarsit = e.DataSfarsit,
                EsteToataZiua = e.EsteToataZiua,
                TipEveniment = e.TipEveniment,
                GrupRecurentaId = e.GrupRecurentaId
            })
            .ToListAsync();
    }

    public async Task<EvenimentCalendarDto?> GetByIdAsync(Guid evenimentId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        return await _context.EvenimenteCalendar
            .Where(e => e.Id == evenimentId)
            .Select(e => new EvenimentCalendarDto
            {
                Id = e.Id,
                ProiectId = e.ProiectId,
                ProiectNume = e.Proiect != null ? e.Proiect.Nume : null,
                Titlu = e.Titlu,
                Descriere = e.Descriere,
                DataInceput = e.DataInceput,
                DataSfarsit = e.DataSfarsit,
                EsteToataZiua = e.EsteToataZiua,
                TipEveniment = e.TipEveniment,
                GrupRecurentaId = e.GrupRecurentaId
            })
            .FirstOrDefaultAsync();
    }

    public async Task<(Guid? Id, string? Eroare)> CreateAsync(EvenimentCalendarFormDto dto)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;
        var creatorUserId = _currentUserContext.UserId!.Value;

        if (dto.Recurenta == TipRecurenta.NuSeRepeta)
        {
            var eveniment = ConstruiesteEveniment(dto, tenantId, creatorUserId, dto.DataInceput, dto.DataSfarsit, grupRecurentaId: null);
            _context.EvenimenteCalendar.Add(eveniment);
            await _context.SaveChangesAsync();
            return (eveniment.Id, null);
        }

        if (dto.DataSfarsitRecurenta is null)
        {
            return (null, "Alege o dată de sfârșit pentru recurență.");
        }
        if (dto.DataSfarsitRecurenta.Value.Date < dto.DataInceput.Date)
        {
            return (null, "Data de sfârșit a recurenței nu poate fi înainte de data de început.");
        }

        var durata = dto.DataSfarsit - dto.DataInceput;
        var dateInstante = new List<DateTime>();
        var dataCurenta = dto.DataInceput;
        while (dataCurenta.Date <= dto.DataSfarsitRecurenta.Value.Date)
        {
            dateInstante.Add(dataCurenta);
            if (dateInstante.Count > MaxInstanteRecurenta)
            {
                return (null, $"Recurența ar genera peste {MaxInstanteRecurenta} evenimente — alege un interval mai scurt.");
            }

            dataCurenta = dto.Recurenta == TipRecurenta.Saptamanal ? dataCurenta.AddDays(7) : dataCurenta.AddMonths(1);
        }

        var grupRecurentaId = Guid.NewGuid();
        var instante = dateInstante
            .Select(d => ConstruiesteEveniment(dto, tenantId, creatorUserId, d, d + durata, grupRecurentaId))
            .ToList();

        _context.EvenimenteCalendar.AddRange(instante);
        await _context.SaveChangesAsync();
        return (instante[0].Id, null);
    }

    private static EvenimentCalendar ConstruiesteEveniment(
        EvenimentCalendarFormDto dto, Guid tenantId, Guid creatorUserId,
        DateTime dataInceput, DateTime dataSfarsit, Guid? grupRecurentaId) => new()
    {
        TenantId = tenantId,
        ProiectId = dto.ProiectId,
        Titlu = dto.Titlu,
        Descriere = dto.Descriere,
        DataInceput = dataInceput,
        DataSfarsit = dataSfarsit,
        EsteToataZiua = dto.EsteToataZiua,
        TipEveniment = dto.TipEveniment,
        GrupRecurentaId = grupRecurentaId,
        CreatedBy = creatorUserId
    };

    public async Task UpdateAsync(Guid evenimentId, EvenimentCalendarFormDto dto, PortiuneRecurenta portiune = PortiuneRecurenta.DoarAcesta)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var modificatDe = _currentUserContext.UserId!.Value;

        var eveniment = await _context.EvenimenteCalendar.FirstOrDefaultAsync(e => e.Id == evenimentId);
        if (eveniment is null)
        {
            return;
        }

        // Reținută ÎNAINTE de a suprascrie DataInceput cu valoarea nouă — "viitoarele" din
        // serie se determină relativ la poziția ORIGINALĂ a acestei instanțe, nu la noua
        // dată aleasă (care ar putea muta instanța curentă înainte/înapoi în serie).
        var dataInceputOriginala = eveniment.DataInceput;

        eveniment.ProiectId = dto.ProiectId;
        eveniment.Titlu = dto.Titlu;
        eveniment.Descriere = dto.Descriere;
        eveniment.DataInceput = dto.DataInceput;
        eveniment.DataSfarsit = dto.DataSfarsit;
        eveniment.EsteToataZiua = dto.EsteToataZiua;
        eveniment.TipEveniment = dto.TipEveniment;
        eveniment.UpdatedAt = DateTime.UtcNow;
        eveniment.ModifiedBy = modificatDe;

        if (portiune == PortiuneRecurenta.AcestaSiViitoarele && eveniment.GrupRecurentaId is not null)
        {
            var viitoare = await _context.EvenimenteCalendar
                .Where(e => e.GrupRecurentaId == eveniment.GrupRecurentaId
                    && e.Id != eveniment.Id
                    && e.DataInceput > dataInceputOriginala)
                .ToListAsync();

            // Doar câmpurile "de conținut" se propagă — data rămâne a fiecărei instanțe,
            // altfel le-am suprapune pe toate peste data acesteia.
            foreach (var e in viitoare)
            {
                e.ProiectId = dto.ProiectId;
                e.Titlu = dto.Titlu;
                e.Descriere = dto.Descriere;
                e.EsteToataZiua = dto.EsteToataZiua;
                e.TipEveniment = dto.TipEveniment;
                e.UpdatedAt = DateTime.UtcNow;
                e.ModifiedBy = modificatDe;
            }
        }

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid evenimentId, PortiuneRecurenta portiune = PortiuneRecurenta.DoarAcesta)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var stersDe = _currentUserContext.UserId!.Value;

        var eveniment = await _context.EvenimenteCalendar.FirstOrDefaultAsync(e => e.Id == evenimentId);
        if (eveniment is null)
        {
            return;
        }

        var deSters = new List<EvenimentCalendar> { eveniment };

        if (portiune == PortiuneRecurenta.AcestaSiViitoarele && eveniment.GrupRecurentaId is not null)
        {
            var viitoare = await _context.EvenimenteCalendar
                .Where(e => e.GrupRecurentaId == eveniment.GrupRecurentaId
                    && e.Id != eveniment.Id
                    && e.DataInceput > eveniment.DataInceput)
                .ToListAsync();
            deSters.AddRange(viitoare);
        }

        foreach (var e in deSters)
        {
            e.EsteSters = true;
            e.UpdatedAt = DateTime.UtcNow;
            e.ModifiedBy = stersDe;
        }

        await _context.SaveChangesAsync();
    }
}
