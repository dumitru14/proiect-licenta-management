using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Domain.Constants;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Infrastructure.Data;

/// <summary>
/// Populează baza de date cu date de test: 2 tenanți, useri cu roluri, un proiect
/// demo cu taskuri și dependențe. Rulează o singură dată (verifică dacă există deja
/// tenanți) — gândit pentru mediul de dezvoltare, nu pentru producție.
/// </summary>
public static class DbSeeder
{
    private const string ParolaDemo = "Parola123!";

    public static async Task SeedAsync(AppDbContext context)
    {
        if (await context.Tenanti.AnyAsync())
        {
            return;
        }

        var hasher = new PasswordHasher<ApplicationUser>();

        var rolAdmin = CreateRol(RoluriGlobale.TenantAdmin);
        var rolManager = CreateRol(RoluriGlobale.ProjectManager);
        var rolMembru = CreateRol(RoluriGlobale.TeamMember);
        var rolPlatformOwner = CreateRol(RoluriGlobale.PlatformOwner);
        await context.Roles.AddRangeAsync(rolAdmin, rolManager, rolMembru, rolPlatformOwner);

        var tenantAcme = new Tenant { Nume = "Acme Software", Slug = "acme" };
        var tenantBeta = new Tenant { Nume = "Beta Studio", Slug = "beta" };
        await context.Tenanti.AddRangeAsync(tenantAcme, tenantBeta);

        var adminAcme = CreateUser(hasher, tenantAcme.Id, "admin@acme.test", "Ana", "Admin");
        var pmAcme = CreateUser(hasher, tenantAcme.Id, "pm@acme.test", "Paul", "Manager");
        var memberAcme = CreateUser(hasher, tenantAcme.Id, "membru@acme.test", "Maria", "Membru");
        var adminBeta = CreateUser(hasher, tenantBeta.Id, "admin@beta.test", "Bogdan", "Admin");
        var memberBeta = CreateUser(hasher, tenantBeta.Id, "membru@beta.test", "Bianca", "Membru");

        // Cont unic PlatformOwner, fără tenant (TenantId = null) — construit direct, nu
        // prin CreateUser (al cărui parametru tenantId e nenulabil, folosit de cei 5 useri
        // de mai sus). Un singur cont e suficient pt. demonstrație.
        var platformOwner = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            TenantId = null,
            UserName = "owner@platforma.test",
            NormalizedUserName = "OWNER@PLATFORMA.TEST",
            Email = "owner@platforma.test",
            NormalizedEmail = "OWNER@PLATFORMA.TEST",
            EmailConfirmed = true,
            Prenume = "Platform",
            Nume = "Owner",
            SecurityStamp = Guid.NewGuid().ToString("N")
        };
        platformOwner.PasswordHash = hasher.HashPassword(platformOwner, ParolaDemo);

        await context.Users.AddRangeAsync(adminAcme, pmAcme, memberAcme, adminBeta, memberBeta, platformOwner);

        await context.UserRoles.AddRangeAsync(
            new IdentityUserRole<Guid> { UserId = adminAcme.Id, RoleId = rolAdmin.Id },
            new IdentityUserRole<Guid> { UserId = pmAcme.Id, RoleId = rolManager.Id },
            new IdentityUserRole<Guid> { UserId = memberAcme.Id, RoleId = rolMembru.Id },
            new IdentityUserRole<Guid> { UserId = adminBeta.Id, RoleId = rolAdmin.Id },
            new IdentityUserRole<Guid> { UserId = memberBeta.Id, RoleId = rolMembru.Id },
            new IdentityUserRole<Guid> { UserId = platformOwner.Id, RoleId = rolPlatformOwner.Id });

        var dataInceput = DateTime.UtcNow.Date;
        var proiectDemo = new Proiect
        {
            TenantId = tenantAcme.Id,
            Nume = "Website Corporate",
            Descriere = "Refacere site de prezentare al companiei",
            DataInceput = dataInceput,
            DataFinalizarePlanificata = dataInceput.AddMonths(2),
            Status = StatusProiect.InDesfasurare,
            Prioritate = Prioritate.Ridicata,
            BugetPlanificat = 50000m
        };
        await context.Proiecte.AddAsync(proiectDemo);

        await context.RoluriProiect.AddRangeAsync(
            new RolProiect { TenantId = tenantAcme.Id, ProiectId = proiectDemo.Id, UtilizatorId = pmAcme.Id, Rol = RolProiectTip.Owner },
            new RolProiect { TenantId = tenantAcme.Id, ProiectId = proiectDemo.Id, UtilizatorId = memberAcme.Id, Rol = RolProiectTip.Contributor },
            new RolProiect { TenantId = tenantAcme.Id, ProiectId = proiectDemo.Id, UtilizatorId = adminAcme.Id, Rol = RolProiectTip.Viewer });

        var taskAnaliza = new TaskItem
        {
            TenantId = tenantAcme.Id,
            ProiectId = proiectDemo.Id,
            Titlu = "Analiză cerințe",
            DataInceput = dataInceput,
            DataScadenta = dataInceput.AddDays(7),
            Status = StatusTask.Finalizat,
            Prioritate = Prioritate.Ridicata,
            ProcentFinalizare = 100
        };
        var taskDesign = new TaskItem
        {
            TenantId = tenantAcme.Id,
            ProiectId = proiectDemo.Id,
            Titlu = "Design UI/UX",
            DataInceput = dataInceput.AddDays(7),
            DataScadenta = dataInceput.AddDays(21),
            Status = StatusTask.InLucru,
            Prioritate = Prioritate.Medie,
            ProcentFinalizare = 40
        };
        var taskDezvoltare = new TaskItem
        {
            TenantId = tenantAcme.Id,
            ProiectId = proiectDemo.Id,
            Titlu = "Dezvoltare front-end",
            DataInceput = dataInceput.AddDays(21),
            DataScadenta = dataInceput.AddDays(45),
            Status = StatusTask.DeFacut,
            Prioritate = Prioritate.Medie,
            ProcentFinalizare = 0
        };
        var taskLansare = new TaskItem
        {
            TenantId = tenantAcme.Id,
            ProiectId = proiectDemo.Id,
            Titlu = "Lansare site",
            DataInceput = dataInceput.AddDays(45),
            DataScadenta = dataInceput.AddDays(46),
            Status = StatusTask.DeFacut,
            Prioritate = Prioritate.Critica,
            ProcentFinalizare = 0
        };
        await context.Taskuri.AddRangeAsync(taskAnaliza, taskDesign, taskDezvoltare, taskLansare);

        await context.AsignatiTaskuri.AddRangeAsync(
            new TaskAsignat { TenantId = tenantAcme.Id, TaskItemId = taskAnaliza.Id, UtilizatorId = pmAcme.Id },
            new TaskAsignat { TenantId = tenantAcme.Id, TaskItemId = taskDesign.Id, UtilizatorId = memberAcme.Id },
            new TaskAsignat { TenantId = tenantAcme.Id, TaskItemId = taskDezvoltare.Id, UtilizatorId = memberAcme.Id });

        await context.DependenteTaskuri.AddRangeAsync(
            new TaskDependency { TenantId = tenantAcme.Id, PredecesorTaskId = taskAnaliza.Id, SuccesorTaskId = taskDesign.Id, TipDependenta = TipDependentaTask.FinishToStart },
            new TaskDependency { TenantId = tenantAcme.Id, PredecesorTaskId = taskDesign.Id, SuccesorTaskId = taskDezvoltare.Id, TipDependenta = TipDependentaTask.FinishToStart },
            new TaskDependency { TenantId = tenantAcme.Id, PredecesorTaskId = taskDezvoltare.Id, SuccesorTaskId = taskLansare.Id, TipDependenta = TipDependentaTask.FinishToStart });

        await context.SaveChangesAsync();
    }

    private static IdentityRole<Guid> CreateRol(string nume) => new(nume)
    {
        NormalizedName = nume.ToUpperInvariant()
    };

    private static ApplicationUser CreateUser(
        PasswordHasher<ApplicationUser> hasher, Guid tenantId, string email, string prenume, string nume)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true,
            Prenume = prenume,
            Nume = nume,
            SecurityStamp = Guid.NewGuid().ToString("N")
        };
        user.PasswordHash = hasher.HashPassword(user, ParolaDemo);
        return user;
    }
}
