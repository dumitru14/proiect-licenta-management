using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Application.Utilizatori;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

/// <summary>
/// Apelat atât din App.razor (randare inițială, ca să setăm data-bs-theme corect din
/// prima) cât și din NavMenu (componentă persistentă pe circuit, butonul de toggle) —
/// exact ca AlertaService.GetNumarNecititeAsync, folosește propriul scope DI la fiecare
/// apel, nu AppDbContext-ul circuitului. Vezi decizii-arhitecturale.md #8.
/// </summary>
public class UserThemeService : IUserThemeService
{
    private const string TemaImplicita = "dark";

    private readonly ICurrentUserContext _currentUserContext;
    private readonly IServiceScopeFactory _scopeFactory;

    public UserThemeService(ICurrentUserContext currentUserContext, IServiceScopeFactory scopeFactory)
    {
        _currentUserContext = currentUserContext;
        _scopeFactory = scopeFactory;
    }

    public async Task<string> GetTemaCurentaAsync()
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        if (!_currentUserContext.EsteAutentificat || _currentUserContext.UserId is null)
        {
            return TemaImplicita;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var tema = await context.Users
            .Where(u => u.Id == _currentUserContext.UserId.Value)
            .Select(u => u.TemaPreferata)
            .FirstOrDefaultAsync();

        return string.IsNullOrWhiteSpace(tema) ? TemaImplicita : tema;
    }

    public async Task SetTemaAsync(string tema)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        if (!_currentUserContext.EsteAutentificat || _currentUserContext.UserId is null)
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == _currentUserContext.UserId.Value);
        if (user is null)
        {
            return;
        }

        user.TemaPreferata = tema == "light" ? "light" : "dark";
        await context.SaveChangesAsync();
    }
}
