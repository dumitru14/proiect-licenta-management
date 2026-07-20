namespace ProiectLicenta.Web.Components.Common;

/// <summary>
/// Nume de luni în română. Serverul nu rulează cu cultura ro-RO (ar schimba și
/// formatarea numerică peste tot), deci "MMMM"/"MMM" din DateTime.ToString ies în
/// engleză — de-asta traducem explicit, doar pentru afișare.
/// </summary>
public static class DataRoHelper
{
    private static readonly string[] LuniComplete =
    [
        "ianuarie", "februarie", "martie", "aprilie", "mai", "iunie",
        "iulie", "august", "septembrie", "octombrie", "noiembrie", "decembrie"
    ];

    private static readonly string[] LuniScurte =
    [
        "Ian", "Feb", "Mar", "Apr", "Mai", "Iun",
        "Iul", "Aug", "Sep", "Oct", "Noi", "Dec"
    ];

    public static string LunaAn(DateTime data) => $"{LuniComplete[data.Month - 1]} {data.Year}";

    public static string LunaScurtaAn(DateTime data) => $"{LuniScurte[data.Month - 1]} {data.Year}";
}
