using Microsoft.AspNetCore.Authorization;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Authorization;

/// <summary>
/// Cerință de autorizare per-proiect: utilizatorul trebuie să aibă, în RolProiect,
/// un rol cel puțin la fel de privilegiat ca <see cref="RolMinimNecesar"/>.
/// Resursa evaluată de handler e Guid-ul ProiectId-ului (vezi RolProiectAuthorizationHandler).
/// </summary>
public class RolProiectRequirement : IAuthorizationRequirement
{
    public RolProiectTip RolMinimNecesar { get; }

    public RolProiectRequirement(RolProiectTip rolMinimNecesar)
    {
        RolMinimNecesar = rolMinimNecesar;
    }
}
