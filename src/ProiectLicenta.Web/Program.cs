using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.AdministrarePlatforma;
using ProiectLicenta.Application.Alerte;
using ProiectLicenta.Application.Audit;
using ProiectLicenta.Application.Authorization;
using ProiectLicenta.Application.Calendar;
using ProiectLicenta.Application.Cautare;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Application.Costuri;
using ProiectLicenta.Application.Dashboard;
using ProiectLicenta.Application.Invitatii;
using ProiectLicenta.Application.Proiecte;
using ProiectLicenta.Application.Resurse;
using ProiectLicenta.Application.Taskuri;
using ProiectLicenta.Application.Utilizatori;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Domain.Enums;
using ProiectLicenta.Infrastructure.Authorization;
using ProiectLicenta.Infrastructure.BackgroundJobs;
using ProiectLicenta.Infrastructure.Data;
using ProiectLicenta.Infrastructure.Identity;
using ProiectLicenta.Infrastructure.Services;
using ProiectLicenta.Web.Components;
using ProiectLicenta.Web.Components.Account;
using ProiectLicenta.Web.Services;

// Licență Community (gratuită, non-comercial) — obligatorie de setat explicit,
// altfel QuestPDF aruncă excepție la prima generare de document.
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ICurrentUserContext ține (per circuit/request) userul + tenantul curent, populat din
// AuthenticationStateProvider — apelat idempotent din serviciile Infrastructure înainte
// de orice interogare. AppDbContext îl folosește pentru filtrul global de tenant.
builder.Services.AddScoped<ICurrentUserContext, CurrentUserContext>();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        // Nu avem flux de confirmare email (nu există Register public — userii vin din
        // seed sau din invitații create de un TenantAdmin).
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

// Înlocuiește factory-ul standard de claims ca să adăugăm "tenant_id" la login.
builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, AppUserClaimsPrincipalFactory>();

// Authorization Handler custom pt. RolProiect (contribuția originală: autorizare per-proiect).
builder.Services.AddScoped<IAuthorizationHandler, RolProiectAuthorizationHandler>();

builder.Services.AddScoped<IProiectService, ProiectService>();
builder.Services.AddScoped<ITaskItemService, TaskItemService>();
builder.Services.AddScoped<ITaskCommentService, TaskCommentService>();
builder.Services.AddScoped<IWorkLogService, WorkLogService>();
builder.Services.AddScoped<IUserDirectoryService, UserDirectoryService>();
builder.Services.AddScoped<IUserThemeService, UserThemeService>();
builder.Services.AddScoped<IGlobalSearchService, GlobalSearchService>();
builder.Services.AddScoped<IResursaService, ResursaService>();
builder.Services.AddScoped<ICheltuialaService, CheltuialaService>();
builder.Services.AddScoped<IEvenimentCalendarService, EvenimentCalendarService>();
builder.Services.AddScoped<IAlertaService, AlertaService>();
builder.Services.AddScoped<IAlertaGenerationService, AlertaGenerationService>();

// Singleton (nu scoped) — un singur registru de abonamente pe tot procesul, ca toate
// circuitele Blazor active să se poată abona la notificări live de alerte.
builder.Services.AddSingleton<IAlertaNotifier, AlertaNotifier>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IInvitationService, InvitationService>();
builder.Services.AddScoped<IPlatformAdminService, PlatformAdminService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();

// Sistem proactiv de alerte: rulează IAlertaGenerationService la interval fix, nu doar
// la cerere (vezi decizii-arhitecturale.md #7).
builder.Services.AddHostedService<AlertaBackgroundJob>();

builder.Services.AddAuthorizationBuilder()
    // Fallback: orice pagină fără [AllowAnonymous] cere autentificare (aplicația e
    // în întregime "din spatele" login-ului, cu excepția Account/Login).
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build())
    .AddPolicy(PoliticiAutorizare.ProiectViewer, p =>
        p.Requirements.Add(new RolProiectRequirement(RolProiectTip.Viewer)))
    .AddPolicy(PoliticiAutorizare.ProiectContributor, p =>
        p.Requirements.Add(new RolProiectRequirement(RolProiectTip.Contributor)))
    .AddPolicy(PoliticiAutorizare.ProiectOwner, p =>
        p.Requirements.Add(new RolProiectRequirement(RolProiectTip.Owner)));

var app = builder.Build();

// La pornire, în Development: aplicăm migrațiile și populăm baza cu date de test.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(db);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

// AllowAnonymous explicit: FallbackPolicy (RequireAuthenticatedUser) de mai sus s-ar
// aplica altfel și fișierelor statice (CSS/JS), pentru că MapStaticAssets înregistrează
// endpoint-uri reale în routing, fără [AllowAnonymous] implicit — fără linia asta,
// un vizitator neautentificat nu poate încărca bootstrap.min.css pe pagina de login.
app.MapStaticAssets().AllowAnonymous();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Endpoint-uri suplimentare necesare paginilor Identity (POST /Account/Logout).
app.MapAdditionalIdentityEndpoints();

app.Run();
