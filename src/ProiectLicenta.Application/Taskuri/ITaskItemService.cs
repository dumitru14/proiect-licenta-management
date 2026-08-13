using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Taskuri;

/// <summary>Vezi nota din IProiectService: TenantId/UserId curent se citesc intern, nu se pasează.</summary>
public interface ITaskItemService
{
    Task<List<TaskItemDto>> GetTaskuriByProiectAsync(Guid proiectId);

    Task<TaskItemDto?> GetByIdAsync(Guid taskId);

    Task<Guid> CreateAsync(Guid proiectId, TaskItemFormDto dto);

    /// <summary>
    /// Null = succes. Dacă dto.Status diferă de statusul curent, verifică server-side
    /// că apelantul e asignat pe task sau Owner pe proiect — altfel întoarce eroare și
    /// NU salvează nimic (nici celelalte câmpuri), ca userul să nu creadă că modificarea
    /// parțială a reușit.
    /// </summary>
    Task<string?> UpdateAsync(Guid taskId, TaskItemFormDto dto);

    /// <summary>
    /// Actualizare punctuală a intervalului (folosită de drag/resize pe Gantt) — nu
    /// atinge celelalte câmpuri, spre deosebire de UpdateAsync. Null = succes.
    /// </summary>
    Task<string?> ActualizeazaProgramareAsync(Guid taskId, DateTime dataInceput, DateTime dataScadenta);

    /// <summary>
    /// Actualizare punctuală a statusului (folosită de drag&amp;drop pe Board-ul Kanban) —
    /// nu atinge celelalte câmpuri, spre deosebire de UpdateAsync. Null = succes; altfel
    /// mesaj de eroare (apelant neasignat pe task și neOwner pe proiect).
    /// </summary>
    Task<string?> ActualizeazaStatusAsync(Guid taskId, StatusTask statusNou);

    /// <summary>
    /// True dacă apelantul curent e asignat pe task sau Owner pe proiectul taskului —
    /// condiția care deblochează accesul complet la task: editarea lui (orice câmp, nu
    /// doar oră/status), plus vizualizarea și editarea dependențelor, resurselor alocate,
    /// orelor lucrate și comentariilor. Un Contributor neasignat (și nici Owner) vede doar
    /// titlu/descriere/status/dată, fără nimic altceva, și nu poate edita nimic pe task.
    /// </summary>
    Task<bool> AreAccesCompletAsync(Guid taskId);

    Task SoftDeleteAsync(Guid taskId);

    /// <summary>Taskurile din același proiect, exceptând taskul curent — pentru dropdown-ul de dependențe.</summary>
    Task<List<(Guid Id, string Titlu)>> GetTaskuriPentruSelectieAsync(Guid proiectId, Guid excludeTaskId);

    Task<List<TaskDependencyDto>> GetDependenteAsync(Guid proiectId);

    Task<string?> AddDependencyAsync(
        Guid predecesorTaskId, Guid succesorTaskId, TipDependentaTask tip, int intarziereZile);

    /// <summary>Null = succes; altfel mesaj de eroare (apelant fără acces complet pe niciunul din cele două taskuri legate).</summary>
    Task<string?> RemoveDependencyAsync(Guid dependencyId);
}
