using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Application.Dashboard;
using ProiectLicenta.Domain.Common;
using ProiectLicenta.Domain.Enums;
using ProiectLicenta.Infrastructure.Data;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ProiectLicenta.Infrastructure.Services;

public class DashboardService : IDashboardService
{
    private const int ZilePragTermenApropiat = 7;

    private readonly AppDbContext _context;
    private readonly ICurrentUserContext _currentUserContext;

    public DashboardService(AppDbContext context, ICurrentUserContext currentUserContext)
    {
        _context = context;
        _currentUserContext = currentUserContext;
    }

    public async Task<DashboardDto> GetDashboardAsync()
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var userId = _currentUserContext.UserId!.Value;

        var azi = DateTime.UtcNow.Date;
        var pragTermenApropiat = azi.AddDays(ZilePragTermenApropiat);

        var proiecteIdAccesibileToate = await _context.RoluriProiect
            .Where(r => r.UtilizatorId == userId)
            .Select(r => r.ProiectId)
            .ToListAsync();

        // Proiectele arhivate nu intră în niciun calcul de Dashboard (nici măcar indirect,
        // prin taskurile/cheltuielile lor) — de-aia recalculăm lista de id-uri accesibile
        // DUPĂ ce excludem arhivatele, în loc să filtrăm doar rândul "proiecte" de mai jos.
        var proiecte = await _context.Proiecte
            .Where(p => proiecteIdAccesibileToate.Contains(p.Id) && !p.EsteArhivat)
            .Select(p => new { p.Id, p.Nume, p.Status, p.BugetPlanificat, p.CreatedAt })
            .ToListAsync();

        var proiecteIdAccesibile = proiecte.Select(p => p.Id).ToList();

        var taskuri = await _context.Taskuri
            .Where(t => proiecteIdAccesibile.Contains(t.ProiectId))
            .Select(t => new { t.Id, t.ProiectId, t.Titlu, t.Status, t.DataScadenta, t.DataFinalizareReala })
            .ToListAsync();

        var cheltuieliPeProiect = await _context.CheltuieliProiect
            .Where(c => proiecteIdAccesibile.Contains(c.ProiectId))
            .GroupBy(c => c.ProiectId)
            .Select(g => new { ProiectId = g.Key, Total = g.Sum(c => c.Suma) })
            .ToListAsync();

        var alerteNecitite = await _context.Alerte
            .CountAsync(a => a.UtilizatorId == userId && !a.EsteCitita);

        var proiectNumeById = proiecte.ToDictionary(p => p.Id, p => p.Nume);
        var cheltuitById = cheltuieliPeProiect.ToDictionary(c => c.ProiectId, c => c.Total);

        // Ferestre de 14 zile pt. mini-sparkline-uri pe Dashboard — grupare pe date REALE
        // deja înregistrate (DataFinalizareReala / DataDeclansare), nu date simulate.
        var acum14Zile = azi.AddDays(-13);

        var alerteDinFereastra = await _context.Alerte
            .Where(a => a.UtilizatorId == userId && a.DataDeclansare.Date >= acum14Zile)
            .Select(a => a.DataDeclansare.Date)
            .ToListAsync();

        var taskuriFinalizatePeZi = taskuri
            .Where(t => t.DataFinalizareReala.HasValue && t.DataFinalizareReala.Value.Date >= acum14Zile)
            .GroupBy(t => t.DataFinalizareReala!.Value.Date)
            .ToDictionary(g => g.Key, g => g.Count());

        var alertePeZi = alerteDinFereastra
            .GroupBy(d => d)
            .ToDictionary(g => g.Key, g => g.Count());

        var taskuriFinalizatePe14Zile = new List<int>();
        var alertePe14ZileLista = new List<int>();
        for (var zi = acum14Zile; zi <= azi; zi = zi.AddDays(1))
        {
            taskuriFinalizatePe14Zile.Add(taskuriFinalizatePeZi.GetValueOrDefault(zi, 0));
            alertePe14ZileLista.Add(alertePeZi.GetValueOrDefault(zi, 0));
        }

        var ceaMaiVecheIntarziereZile = taskuri
            .Where(t => t.Status != StatusTask.Finalizat && t.DataScadenta.Date < azi)
            .Select(t => (azi - t.DataScadenta.Date).Days)
            .DefaultIfEmpty(0)
            .Max();

        var acum30Zile = azi.AddDays(-30);
        var proiecteNoiUltimele30Zile = proiecte.Count(p => p.CreatedAt.Date >= acum30Zile);

        return new DashboardDto
        {
            TaskuriFinalizatePe14Zile = taskuriFinalizatePe14Zile,
            AlertePe14Zile = alertePe14ZileLista,
            CeaMaiVecheIntarziereZile = ceaMaiVecheIntarziereZile,
            ProiecteNoiUltimele30Zile = proiecteNoiUltimele30Zile,
            ProiecteActive = proiecte.Count(p => p.Status != StatusProiect.Finalizat && p.Status != StatusProiect.Anulat),
            TaskuriDeschise = taskuri.Count(t => t.Status != StatusTask.Finalizat),
            TaskuriIntarziate = taskuri.Count(t => t.Status != StatusTask.Finalizat && t.DataScadenta.Date < azi),
            AlerteNecitite = alerteNecitite,

            ProiectePeStatus = Enum.GetValues<StatusProiect>()
                .Select(s => new ProiectStatusCountDto { Status = s, Numar = proiecte.Count(p => p.Status == s) })
                .Where(dto => dto.Numar > 0)
                .ToList(),

            TaskuriPeStatus = Enum.GetValues<StatusTask>()
                .Select(s => new TaskStatusCountDto { Status = s, Numar = taskuri.Count(t => t.Status == s) })
                .Where(dto => dto.Numar > 0)
                .ToList(),

            BugetPeProiect = proiecte
                .Select(p => new BugetProiectDto
                {
                    ProiectId = p.Id,
                    ProiectNume = p.Nume,
                    BugetPlanificat = p.BugetPlanificat,
                    TotalCheltuit = cheltuitById.GetValueOrDefault(p.Id, 0m)
                })
                .OrderByDescending(b => b.BugetPlanificat)
                .ToList(),

            TaskuriTermenApropiat = taskuri
                .Where(t => t.Status != StatusTask.Finalizat && t.DataScadenta.Date <= pragTermenApropiat)
                .OrderBy(t => t.DataScadenta)
                .Take(10)
                .Select(t => new TaskTermenDto
                {
                    TaskId = t.Id,
                    ProiectId = t.ProiectId,
                    ProiectNume = proiectNumeById.GetValueOrDefault(t.ProiectId, ""),
                    Titlu = t.Titlu,
                    DataScadenta = t.DataScadenta,
                    EsteIntarziat = t.DataScadenta.Date < azi
                })
                .ToList()
        };
    }

    public async Task<byte[]> GenereazaRaportPdfAsync()
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;

        var tenantNume = await _context.Tenanti
            .Where(t => t.Id == tenantId)
            .Select(t => t.Nume)
            .FirstOrDefaultAsync() ?? "";

        var dashboard = await GetDashboardAsync();
        var dataGenerare = DateTime.Now;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.5f, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                page.Header().Column(col =>
                {
                    col.Item().Text("Raport Dashboard").FontSize(20).Bold();
                    col.Item().Text(tenantNume).FontSize(12).FontColor(Colors.Grey.Darken2);
                    col.Item().Text($"Generat la {dataGenerare:dd.MM.yyyy HH:mm}").FontSize(9).FontColor(Colors.Grey.Medium);
                    col.Item().PaddingTop(8).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
                });

                page.Content().PaddingTop(12).Column(col =>
                {
                    col.Spacing(16);

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Element(c => StatTile(c, "Proiecte active", dashboard.ProiecteActive.ToString()));
                        row.RelativeItem().Element(c => StatTile(c, "Taskuri deschise", dashboard.TaskuriDeschise.ToString()));
                        row.RelativeItem().Element(c => StatTile(c, "Taskuri întârziate", dashboard.TaskuriIntarziate.ToString()));
                        row.RelativeItem().Element(c => StatTile(c, "Alerte necitite", dashboard.AlerteNecitite.ToString()));
                    });

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Element(c => SectiuneBareStatus(
                            c,
                            "Proiecte după status",
                            dashboard.ProiectePeStatus.Select(s => (s.Status.LaEticheta(), s.Numar, ProiectStatusHex(s.Status))).ToList()));

                        row.ConstantItem(16);

                        row.RelativeItem().Element(c => SectiuneBareStatus(
                            c,
                            "Taskuri după status",
                            dashboard.TaskuriPeStatus.Select(s => (s.Status.LaEticheta(), s.Numar, TaskStatusHex(s.Status))).ToList()));
                    });

                    col.Item().Element(c => SectiuneBuget(c, dashboard.BugetPeProiect));

                    col.Item().Element(c => SectiuneTermene(c, dashboard.TaskuriTermenApropiat));
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.CurrentPageNumber();
                    x.Span(" / ");
                    x.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }

    private static void StatTile(IContainer container, string eticheta, string valoare)
    {
        container.Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(col =>
        {
            col.Item().Text(eticheta).FontSize(9).FontColor(Colors.Grey.Darken1);
            col.Item().PaddingTop(2).Text(valoare).FontSize(20).Bold();
        });
    }

    // Bară orizontală proporțională, aceeași idee ca graficul ApexCharts de pe
    // Dashboard-ul live — dar desenată direct în PDF (static), fără dependență de JS.
    private static void SectiuneBareStatus(IContainer container, string titlu, List<(string Eticheta, int Numar, string Culoare)> items)
    {
        container.Column(col =>
        {
            col.Item().Text(titlu).Bold().FontSize(12);
            col.Item().PaddingTop(4);

            if (items.Count == 0)
            {
                col.Item().Text("Niciun element încă.").FontSize(9).FontColor(Colors.Grey.Medium);
                return;
            }

            var max = items.Max(i => i.Numar);

            foreach (var item in items)
            {
                col.Item().PaddingBottom(5).Row(row =>
                {
                    row.ConstantItem(85).Text(item.Eticheta).FontSize(8.5f);
                    row.RelativeItem().Row(barRow =>
                    {
                        barRow.RelativeItem(item.Numar).Height(11).Background(Color.FromHex(item.Culoare));
                        if (item.Numar < max)
                        {
                            barRow.RelativeItem(max - item.Numar);
                        }
                    });
                    row.ConstantItem(24).AlignRight().Text(item.Numar.ToString()).FontSize(8.5f);
                });
            }
        });
    }

    private static void SectiuneBuget(IContainer container, List<BugetProiectDto> bugete)
    {
        container.Column(col =>
        {
            col.Item().Text("Buget pe proiect").Bold().FontSize(12);
            col.Item().PaddingTop(4);

            if (bugete.Count == 0)
            {
                col.Item().Text("Niciun proiect încă.").FontSize(9).FontColor(Colors.Grey.Medium);
                return;
            }

            col.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(1);
                });

                table.Header(header =>
                {
                    header.Cell().Element(AntetCelula).Text("Proiect");
                    header.Cell().Element(AntetCelula).Text("Planificat (RON)");
                    header.Cell().Element(AntetCelula).Text("Cheltuit (RON)");
                    header.Cell().Element(AntetCelula).Text("%");
                });

                foreach (var b in bugete)
                {
                    var procent = b.BugetPlanificat > 0 ? (double)(b.TotalCheltuit / b.BugetPlanificat) * 100 : 0;
                    var depaseste = b.TotalCheltuit > b.BugetPlanificat;

                    table.Cell().Element(Celula).Text(b.ProiectNume);
                    table.Cell().Element(Celula).Text(b.BugetPlanificat.ToString("N2"));
                    table.Cell().Element(Celula).Text(b.TotalCheltuit.ToString("N2"));
                    table.Cell().Element(Celula).Text($"{procent:N0}%")
                        .FontColor(depaseste ? Colors.Red.Darken1 : Colors.Black);
                }
            });
        });
    }

    private static void SectiuneTermene(IContainer container, List<TaskTermenDto> taskuri)
    {
        container.Column(col =>
        {
            col.Item().Text("Taskuri cu termen apropiat / întârziate").Bold().FontSize(12);
            col.Item().PaddingTop(4);

            if (taskuri.Count == 0)
            {
                col.Item().Text("Niciun task cu termen în următoarele 7 zile.").FontSize(9).FontColor(Colors.Grey.Medium);
                return;
            }

            col.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                });

                table.Header(header =>
                {
                    header.Cell().Element(AntetCelula).Text("Task");
                    header.Cell().Element(AntetCelula).Text("Proiect");
                    header.Cell().Element(AntetCelula).Text("Termen");
                    header.Cell().Element(AntetCelula).Text("Stare");
                });

                foreach (var t in taskuri)
                {
                    table.Cell().Element(Celula).Text(t.Titlu);
                    table.Cell().Element(Celula).Text(t.ProiectNume);
                    table.Cell().Element(Celula).Text(t.DataScadenta.ToString("dd.MM.yyyy"));
                    table.Cell().Element(Celula).Text(t.EsteIntarziat ? "Întârziat" : "Apropiat")
                        .FontColor(t.EsteIntarziat ? Colors.Red.Darken1 : Colors.Orange.Darken1);
                }
            });
        });
    }

    private static IContainer AntetCelula(IContainer container) => container
        .BorderBottom(1).BorderColor(Colors.Grey.Darken1)
        .PaddingVertical(4).PaddingRight(4)
        .DefaultTextStyle(x => x.Bold().FontSize(9));

    private static IContainer Celula(IContainer container) => container
        .BorderBottom(1).BorderColor(Colors.Grey.Lighten2)
        .PaddingVertical(4).PaddingRight(4)
        .DefaultTextStyle(x => x.FontSize(9));

    private static string ProiectStatusHex(StatusProiect status) => status switch
    {
        StatusProiect.Planificat => "#8a8f98",
        StatusProiect.InDesfasurare => "#5e6ad2",
        StatusProiect.InPauza => "#eab308",
        StatusProiect.Finalizat => "#27a644",
        StatusProiect.Anulat => "#e5484d",
        _ => "#8a8f98"
    };

    private static string TaskStatusHex(StatusTask status) => status switch
    {
        StatusTask.DeFacut => "#8a8f98",
        StatusTask.InLucru => "#5e6ad2",
        StatusTask.InRevizuire => "#eab308",
        StatusTask.Finalizat => "#27a644",
        StatusTask.Blocat => "#e5484d",
        _ => "#8a8f98"
    };
}
