using System.Reflection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Domain.Common;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Data;

/// <summary>
/// Contextul EF Core al aplicației. Moștenește IdentityDbContext ca să includă
/// automat tabelele Identity (AspNetUsers, AspNetRoles etc.), peste care adăugăm
/// tabelele de business.
///
/// Două filtre globale sunt aplicate automat, prin reflecție, pe toate entitățile:
/// - soft-delete (EsteSters == false) — pe orice ISoftDeletable;
/// - izolare multitenant (TenantId == tenantul curent) — pe orice ITenantEntity.
/// Când o entitate implementează ambele (cazul general), cele două condiții sunt
/// combinate într-un singur HasQueryFilter — EF Core permite un singur filtru per
/// entitate, un al doilea apel l-ar suprascrie pe primul, nu l-ar adăuga la el.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    private readonly ICurrentUserContext _currentUserContext;

    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUserContext currentUserContext)
        : base(options)
    {
        _currentUserContext = currentUserContext;
    }

    public DbSet<Tenant> Tenanti => Set<Tenant>();
    public DbSet<Invitation> Invitatii => Set<Invitation>();
    public DbSet<Proiect> Proiecte => Set<Proiect>();
    public DbSet<TaskItem> Taskuri => Set<TaskItem>();
    public DbSet<TaskDependency> DependenteTaskuri => Set<TaskDependency>();
    public DbSet<Resursa> Resurse => Set<Resursa>();
    public DbSet<TaskResursa> TaskResurse => Set<TaskResursa>();
    public DbSet<TaskAsignat> AsignatiTaskuri => Set<TaskAsignat>();
    public DbSet<WorkLog> WorkLogs => Set<WorkLog>();
    public DbSet<CheltuialaProiect> CheltuieliProiect => Set<CheltuialaProiect>();
    public DbSet<EvenimentCalendar> EvenimenteCalendar => Set<EvenimentCalendar>();
    public DbSet<Alerta> Alerte => Set<Alerta>();
    public DbSet<RolProiect> RoluriProiect => Set<RolProiect>();
    public DbSet<TaskComment> ComentariiTaskuri => Set<TaskComment>();
    public DbSet<TaskAttachment> AtasamenteTaskuri => Set<TaskAttachment>();
    public DbSet<Tag> Etichete => Set<Tag>();
    public DbSet<TaskTag> EtichetaTaskuri => Set<TaskTag>();
    public DbSet<AuditLog> JurnaleAudit => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        builder.Entity<ApplicationUser>(b =>
        {
            b.HasOne(u => u.Tenant)
                .WithMany(t => t.Utilizatori)
                .HasForeignKey(u => u.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(u => u.TenantId);
        });

        ApplyGlobalQueryFilters(builder);
    }

    private void ApplyGlobalQueryFilters(ModelBuilder builder)
    {
        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            var clrType = entityType.ClrType;
            var esteSoftDeletable = typeof(ISoftDeletable).IsAssignableFrom(clrType);
            var esteTenantEntity = typeof(ITenantEntity).IsAssignableFrom(clrType);

            string? metoda = (esteSoftDeletable, esteTenantEntity) switch
            {
                (true, true) => nameof(SetSoftDeleteAndTenantFilter),
                (true, false) => nameof(SetSoftDeleteFilter),
                (false, true) => nameof(SetTenantFilter),
                _ => null
            };

            if (metoda is null)
            {
                continue;
            }

            typeof(AppDbContext)
                .GetMethod(metoda, BindingFlags.NonPublic | BindingFlags.Instance)!
                .MakeGenericMethod(clrType)
                .Invoke(this, new object[] { builder });
        }
    }

    private void SetSoftDeleteFilter<TEntity>(ModelBuilder builder)
        where TEntity : class, ISoftDeletable
    {
        builder.Entity<TEntity>().HasQueryFilter(e => !e.EsteSters);
    }

    private void SetTenantFilter<TEntity>(ModelBuilder builder)
        where TEntity : class, ITenantEntity
    {
        // _currentUserContext e citit la fiecare execuție a interogării (nu doar la
        // construirea modelului) — de-asta merge chiar dacă e populat mai târziu decât
        // momentul în care AppDbContext a fost instanțiat (vezi ICurrentUserContext).
        builder.Entity<TEntity>().HasQueryFilter(e => e.TenantId == _currentUserContext.TenantId);
    }

    private void SetSoftDeleteAndTenantFilter<TEntity>(ModelBuilder builder)
        where TEntity : class, ISoftDeletable, ITenantEntity
    {
        builder.Entity<TEntity>().HasQueryFilter(e => !e.EsteSters && e.TenantId == _currentUserContext.TenantId);
    }
}
