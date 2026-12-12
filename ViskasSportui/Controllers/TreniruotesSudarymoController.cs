using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Treniruotės sudarymo valdiklis“ – seka „Treniruotės sudarymas“:
// forma → patikrinti pasirinkimus → gauti pratimus → apskaičiuoti apkrovą → paskirstyti laiką → pateikti planą
// → (neprivaloma) išsaugoti treniruotę
public class TreniruotesSudarymoController : TreniruociuPlanavimoControllerBase
{
    // 1–2: atidaryti sudarymo langą
    [HttpGet]
    public IActionResult Sudaryti(int? programaId)
    {
        using var db = new ViskasSportuiDb();
        ParuostiSarasus(db);
        return View(Vaizdas("TreniruotesSudarymoLangas"),
            new TreniruotesFormosModelis { ProgramaId = programaId, TrukmeMinutemis = 45 });
    }

    // 3–11: patvirtinti sudarymą; planas pateikiamas, bet dar neišsaugomas
    [HttpPost]
    public IActionResult Sudaryti(
        [Bind("ProgramaId,Tikslas,TrukmeMinutemis,Intensyvumas")] TreniruotesFormosModelis forma)
    {
        using var db = new ViskasSportuiDb();
        var planas = SudarytiPlana(db, forma, out _);
        if (planas == null) // [pasirinkimai neteisingi] → klaidos pranešimas
        {
            ParuostiSarasus(db);
            return View(Vaizdas("TreniruotesSudarymoLangas"), forma);
        }
        return View(Vaizdas("TreniruotesPlanoLangas"), planas);
    }

    // 12–13: naudotojas nori išsaugoti treniruotę
    [HttpPost]
    public IActionResult Issaugoti(
        [Bind("ProgramaId,Tikslas,TrukmeMinutemis,Intensyvumas")] TreniruotesFormosModelis forma)
    {
        using var db = new ViskasSportuiDb();
        var planas = SudarytiPlana(db, forma, out var programa);
        if (planas == null)
        {
            ParuostiSarasus(db);
            return View(Vaizdas("TreniruotesSudarymoLangas"), forma);
        }

        var pavadinimas = $"{programa!.Pavadinimas} – {DateTime.Today:yyyy-MM-dd}";
        db.Treniruotes.Add(new Treniruote
        {
            Pavadinimas = pavadinimas.Length > 150 ? pavadinimas[..150] : pavadinimas,
            Tikslas = planas.Forma.Tikslas,
            TrukmeMinutemis = planas.Forma.TrukmeMinutemis!.Value,
            Intensyvumas = planas.Forma.Intensyvumas!,
            Aprasymas = string.Join("; ", planas.Punktai.Select(p => $"{p.Pavadinimas} ({p.Minutes} min.)")),
            SudarymoData = DateTime.Today,
            FkNaudotojas = NaudotojoId()!.Value,
            FkTreniruociuPrograma = programa.Id
        });
        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex)
        {
            // Klaida rodoma lange (dažniausia priežastis – lentelės id be AUTO_INCREMENT arba trūkstamas naudotojas)
            ModelState.AddModelError("", "Nepavyko išsaugoti: " + (ex.InnerException?.Message ?? ex.Message));
            return View(Vaizdas("TreniruotesPlanoLangas"), planas);
        }

        planas.Issaugota = true;
        return View(Vaizdas("TreniruotesPlanoLangas"), planas);
    }

    // Papildomai (nėra sekų diagramose): prisijungusio naudotojo išsaugotos treniruotės
    public IActionResult MnoTreniruotes()
    {
        using var db = new ViskasSportuiDb();
        var naudotojoId = NaudotojoId()!.Value;
        var sarasas = db.Treniruotes
            .Include(t => t.TreniruociuPrograma)
            .Where(t => t.FkNaudotojas == naudotojoId)
            .OrderByDescending(t => t.SudarymoData).ThenByDescending(t => t.Id)
            .ToList();
        return View(Vaizdas("MnoTreniruotesLangas"), sarasas);
    }

    // 6–10: tikrinti pasirinkimus, gauti programos pratimus, apskaičiuoti apkrovos lygį,
    // ciklu paskirstyti pratimams laiką ir sudaryti planą. Klaidos įrašomos į ModelState; grąžina null.
    private TreniruotesPlanoModelis? SudarytiPlana(ViskasSportuiDb db, TreniruotesFormosModelis f,
        out TreniruociuPrograma? programa)
    {
        programa = f.ProgramaId == null ? null : db.TreniruociuProgramos.Find(f.ProgramaId);
        if (programa == null)
            ModelState.AddModelError(nameof(f.ProgramaId), "Pasirinkite esamą programą.");
        if (f.TrukmeMinutemis is null or < 10 or > 300)
            ModelState.AddModelError(nameof(f.TrukmeMinutemis), "Trukmė turi būti 10–300 min.");
        if (f.Intensyvumas == null || !Treniruote.IntensyvumoLygiai.Contains(f.Intensyvumas))
            ModelState.AddModelError(nameof(f.Intensyvumas), "Pasirinkite intensyvumą.");
        if (f.Tikslas != null && f.Tikslas.Length > 100)
            ModelState.AddModelError(nameof(f.Tikslas), "Tikslas per ilgas (iki 100 simbolių).");
        if (!ModelState.IsValid) return null;

        // 7: programos pratimai
        var pratimai = programa!.Pratimai
            .Split(new[] { '\n', '\r', ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
        if (pratimai.Count == 0)
        {
            ModelState.AddModelError(nameof(f.ProgramaId), "Pasirinkta programa neturi pratimų.");
            return null;
        }

        // 8: apkrovos lygis = trukmė × intensyvumo koeficientas (1–3)
        int trukme = f.TrukmeMinutemis!.Value;
        int koeficientas = Array.IndexOf(Treniruote.IntensyvumoLygiai, f.Intensyvumas) + 1;
        int tasku = trukme * koeficientas;
        string apkrova = tasku < 60 ? "Maža" : tasku < 150 ? "Vidutinė" : "Didelė";

        // 9: laiko paskirstymas – apšilimas ir atsipalaidavimas, likusį laiką dalijame pratimams
        int apsilimas = Math.Max(3, trukme / 10);
        int pagrindinis = trukme - 2 * apsilimas;
        int vienam = pagrindinis / pratimai.Count;
        if (vienam < 1)
        {
            ModelState.AddModelError(nameof(f.TrukmeMinutemis),
                $"Treniruotė per trumpa: programoje {pratimai.Count} pratimų. Pailginkite trukmę.");
            return null;
        }
        int liekana = pagrindinis % pratimai.Count;

        // 10: sudaryti planą
        var punktai = new List<PlanoPunktas> { new("Apšilimas", apsilimas) };
        for (int i = 0; i < pratimai.Count; i++)
            punktai.Add(new PlanoPunktas(pratimai[i], vienam + (i < liekana ? 1 : 0)));
        punktai.Add(new PlanoPunktas("Atsipalaidavimas", apsilimas));

        return new TreniruotesPlanoModelis
        {
            Forma = new TreniruotesFormosModelis
            {
                ProgramaId = programa.Id,
                Tikslas = string.IsNullOrWhiteSpace(f.Tikslas) ? programa.Tikslas : f.Tikslas.Trim(),
                TrukmeMinutemis = trukme,
                Intensyvumas = f.Intensyvumas
            },
            ProgramosPavadinimas = programa.Pavadinimas,
            ApkrovosLygis = apkrova,
            Punktai = punktai
        };
    }

    private void ParuostiSarasus(ViskasSportuiDb db)
    {
        ViewBag.Programos = db.TreniruociuProgramos.OrderBy(p => p.Pavadinimas).ToList();
        ViewBag.IntensyvumoLygiai = Treniruote.IntensyvumoLygiai;
    }
}
