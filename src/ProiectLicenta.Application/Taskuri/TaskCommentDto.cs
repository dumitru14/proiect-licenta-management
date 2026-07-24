namespace ProiectLicenta.Application.Taskuri;

/// <summary>Rând din lista de comentarii, afișată pe pagina unui task.</summary>
public class TaskCommentDto
{
    public Guid Id { get; set; }
    public Guid AutorUtilizatorId { get; set; }
    public string AutorNumeComplet { get; set; } = string.Empty;
    public string Continut { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
