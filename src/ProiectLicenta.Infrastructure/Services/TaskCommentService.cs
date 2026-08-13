using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Application.Taskuri;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Domain.Enums;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

public class TaskCommentService : ITaskCommentService
{
    private const int LungimeMaximaContinut = 2000;

    private readonly AppDbContext _context;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly ITaskItemService _taskItemService;

    public TaskCommentService(AppDbContext context, ICurrentUserContext currentUserContext, ITaskItemService taskItemService)
    {
        _context = context;
        _currentUserContext = currentUserContext;
        _taskItemService = taskItemService;
    }

    public async Task<List<TaskCommentDto>> GetByTaskAsync(Guid taskId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        return await _context.ComentariiTaskuri
            .Where(c => c.TaskItemId == taskId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new TaskCommentDto
            {
                Id = c.Id,
                AutorUtilizatorId = c.UtilizatorId,
                AutorNumeComplet = c.Utilizator.Prenume + " " + c.Utilizator.Nume,
                Continut = c.Continut,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<string?> CreateAsync(Guid taskId, string continut)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;
        var userId = _currentUserContext.UserId!.Value;

        if (!await _taskItemService.AreAccesCompletAsync(taskId))
        {
            return "Doar persoanele asignate pe acest task sau Owner-ul proiectului pot adăuga comentarii.";
        }

        if (string.IsNullOrWhiteSpace(continut))
        {
            return "Comentariul nu poate fi gol.";
        }

        var continutCurat = continut.Trim();
        if (continutCurat.Length > LungimeMaximaContinut)
        {
            return $"Comentariul poate avea cel mult {LungimeMaximaContinut} de caractere.";
        }

        _context.ComentariiTaskuri.Add(new TaskComment
        {
            TenantId = tenantId,
            TaskItemId = taskId,
            UtilizatorId = userId,
            Continut = continutCurat
        });

        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> DeleteAsync(Guid comentariuId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var userId = _currentUserContext.UserId!.Value;

        var comentariu = await _context.ComentariiTaskuri
            .Include(c => c.TaskItem)
            .FirstOrDefaultAsync(c => c.Id == comentariuId);

        // Deja șters / nu există — idempotent, la fel ca restul StergeX din aplicație.
        if (comentariu is null)
        {
            return null;
        }

        if (comentariu.UtilizatorId != userId)
        {
            // Excepție de moderare: Owner-ul proiectului poate șterge orice comentariu,
            // nu doar autorul — vezi ITaskCommentService pentru raționament.
            var esteOwnerProiect = await _context.RoluriProiect.AsNoTracking().AnyAsync(r =>
                r.ProiectId == comentariu.TaskItem.ProiectId
                && r.UtilizatorId == userId
                && r.Rol == RolProiectTip.Owner);

            if (!esteOwnerProiect)
            {
                return "Poți șterge doar propriile comentarii.";
            }
        }

        _context.ComentariiTaskuri.Remove(comentariu);
        await _context.SaveChangesAsync();
        return null;
    }
}
