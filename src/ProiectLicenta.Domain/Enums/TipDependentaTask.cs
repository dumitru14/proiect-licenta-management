using System.ComponentModel.DataAnnotations;

namespace ProiectLicenta.Domain.Enums;

/// <summary>Tipurile standard de dependențe folosite în diagramele Gantt.</summary>
public enum TipDependentaTask
{
    /// <summary>Succesorul poate începe doar după ce predecesorul se termină.</summary>
    [Display(Name = "Finish-to-Start")]
    FinishToStart = 0,

    /// <summary>Succesorul poate începe doar după ce predecesorul începe.</summary>
    [Display(Name = "Start-to-Start")]
    StartToStart = 1,

    /// <summary>Succesorul se poate termina doar după ce predecesorul se termină.</summary>
    [Display(Name = "Finish-to-Finish")]
    FinishToFinish = 2,

    /// <summary>Succesorul se poate termina doar după ce predecesorul începe.</summary>
    [Display(Name = "Start-to-Finish")]
    StartToFinish = 3
}
