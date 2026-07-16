using System.ComponentModel.DataAnnotations;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Taskuri;

/// <summary>Model de formular, comun creării și editării unui task.</summary>
public class TaskItemFormDto
{
    public Guid? ParentTaskId { get; set; }

    [Required(ErrorMessage = "Titlul e obligatoriu.")]
    [StringLength(300)]
    public string Titlu { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Descriere { get; set; }

    [Required]
    public DateTime DataInceput { get; set; } = DateTime.Today;

    [Required]
    public DateTime DataScadenta { get; set; } = DateTime.Today.AddDays(7);

    public StatusTask Status { get; set; } = StatusTask.DeFacut;

    public Prioritate Prioritate { get; set; } = Prioritate.Medie;

    [Range(0, 100, ErrorMessage = "Procentul trebuie să fie între 0 și 100.")]
    public int ProcentFinalizare { get; set; }

    public bool EsteMilestone { get; set; }

    [Range(0, 10000, ErrorMessage = "Valoare nevalidă.")]
    public decimal? OreEstimate { get; set; }

    public Guid? AsignatUtilizatorId { get; set; }
}
