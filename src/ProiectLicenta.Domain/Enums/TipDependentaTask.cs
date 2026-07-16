namespace ProiectLicenta.Domain.Enums;

/// <summary>Tipurile standard de dependențe folosite în diagramele Gantt.</summary>
public enum TipDependentaTask
{
    /// <summary>Succesorul poate începe doar după ce predecesorul se termină.</summary>
    FinishToStart = 0,

    /// <summary>Succesorul poate începe doar după ce predecesorul începe.</summary>
    StartToStart = 1,

    /// <summary>Succesorul se poate termina doar după ce predecesorul se termină.</summary>
    FinishToFinish = 2,

    /// <summary>Succesorul se poate termina doar după ce predecesorul începe.</summary>
    StartToFinish = 3
}
