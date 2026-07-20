using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace ProiectLicenta.Domain.Common;

/// <summary>Etichetă de afișare (cu diacritice) pentru orice enum decorat cu [Display(Name = "...")].</summary>
public static class EnumEticheteExtensions
{
    public static string LaEticheta(this Enum valoare)
    {
        var membru = valoare.GetType().GetMember(valoare.ToString()).FirstOrDefault();
        var display = membru?.GetCustomAttribute<DisplayAttribute>();
        return display?.Name ?? valoare.ToString();
    }
}
