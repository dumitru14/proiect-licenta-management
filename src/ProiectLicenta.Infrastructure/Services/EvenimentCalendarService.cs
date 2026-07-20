using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Calendar;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

public class EvenimentCalendarService : IEvenimentCalendarService
{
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
                TipEveniment = e.TipEveniment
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
                TipEveniment = e.TipEveniment
            })
            .FirstOrDefaultAsync();
    }

    public async Task<Guid> CreateAsync(EvenimentCalendarFormDto dto)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;
        var creatorUserId = _currentUserContext.UserId!.Value;

        var eveniment = new EvenimentCalendar
        {
            TenantId = tenantId,
            ProiectId = dto.ProiectId,
            Titlu = dto.Titlu,
            Descriere = dto.Descriere,
            DataInceput = dto.DataInceput,
            DataSfarsit = dto.DataSfarsit,
            EsteToataZiua = dto.EsteToataZiua,
            TipEveniment = dto.TipEveniment,
            CreatedBy = creatorUserId
        };

        _context.EvenimenteCalendar.Add(eveniment);
        await _context.SaveChangesAsync();
        return eveniment.Id;
    }

    public async Task UpdateAsync(Guid evenimentId, EvenimentCalendarFormDto dto)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var modificatDe = _currentUserContext.UserId!.Value;

        var eveniment = await _context.EvenimenteCalendar.FirstOrDefaultAsync(e => e.Id == evenimentId);
        if (eveniment is null)
        {
            return;
        }

        eveniment.ProiectId = dto.ProiectId;
        eveniment.Titlu = dto.Titlu;
        eveniment.Descriere = dto.Descriere;
        eveniment.DataInceput = dto.DataInceput;
        eveniment.DataSfarsit = dto.DataSfarsit;
        eveniment.EsteToataZiua = dto.EsteToataZiua;
        eveniment.TipEveniment = dto.TipEveniment;
        eveniment.UpdatedAt = DateTime.UtcNow;
        eveniment.ModifiedBy = modificatDe;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid evenimentId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var stersDe = _currentUserContext.UserId!.Value;

        var eveniment = await _context.EvenimenteCalendar.FirstOrDefaultAsync(e => e.Id == evenimentId);
        if (eveniment is null)
        {
            return;
        }

        eveniment.EsteSters = true;
        eveniment.UpdatedAt = DateTime.UtcNow;
        eveniment.ModifiedBy = stersDe;

        await _context.SaveChangesAsync();
    }
}
