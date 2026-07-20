using System.ComponentModel.DataAnnotations;

namespace ProiectLicenta.Domain.Enums;

/// <summary>
/// Rol la nivel de proiect (RolProiect.Rol) — folosit de Authorization Handler-ul
/// custom pentru a decide ce poate face un utilizator pe un anumit proiect.
/// Owner acoperă și rolul de "manager" al proiectului (acces total).
/// </summary>
public enum RolProiectTip
{
    [Display(Name = "Owner")]
    Owner = 0,

    [Display(Name = "Contributor")]
    Contributor = 1,

    [Display(Name = "Viewer")]
    Viewer = 2
}
