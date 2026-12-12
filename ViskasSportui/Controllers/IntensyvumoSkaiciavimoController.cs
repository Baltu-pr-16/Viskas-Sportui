using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Intensyvumo skaičiavimo valdiklis“ – seka „Sporto intensyvumo skaičiavimas“:
// atidaryti langą → įvesti duomenis (arba įkelti iš CSV) → tikrinti → apskaičiuoti arba pateikti klaidą
public class IntensyvumoSkaiciavimoController : TreniruociuPlanavimoControllerBase
{
    private const long DidziausiasCsvDydis = 100 * 1024;

    // 1–2: atidaryti skaičiavimo langą, pateikti formą
    [HttpGet]
    public IActionResult IntensyvumoSkaiciavimas() =>
        View(Vaizdas("IntensyvumoSkaiciavimoLangas"), new IntensyvumoDuomenys());

    // 3–12: patvirtinti skaičiavimą
    [HttpPost]
    public async Task<IActionResult> IntensyvumoSkaiciavimas(
        [Bind("Trukme,Pulsas,Apkrova")] IntensyvumoDuomenys duomenys, IFormFile? csvFailas)
    {
        bool isCsv = csvFailas is { Length: > 0 };
        if (isCsv) // opt [duomenys iš csv failo]
        {
            ModelState.Clear();
            var klaida = await ItkeltiIsCsv(csvFailas!, duomenys);
            if (klaida != null) ModelState.AddModelError("csvFailas", klaida);
        }

        if (ModelState.IsValid) Tikrinti(duomenys);          // 6: tikrinti įvestus duomenis
        if (!ModelState.IsValid)                              // [duomenys neteisingi] → klaidos pranešimas
            return View(Vaizdas("IntensyvumoSkaiciavimoLangas"), duomenys);

        return View(Vaizdas("SkaiciavimoRezultatoLangas"), Skaiciuoti(duomenys, isCsv)); // 10–11
    }

    private void Tikrinti(IntensyvumoDuomenys d)
    {
        if (d.Trukme is null or < 1 or > 600)
            ModelState.AddModelError(nameof(d.Trukme), "Trukmė turi būti 1–600 min.");
        if (d.Pulsas is null or < 40 or > 220)
            ModelState.AddModelError(nameof(d.Pulsas), "Pulsas turi būti 40–220 dūžių per minutę.");
        if (d.Apkrova is null or < 1 or > 10)
            ModelState.AddModelError(nameof(d.Apkrova), "Apkrova turi būti 1–10.");
    }

    // CSV formatas: viena duomenų eilutė „trukmė;pulsas;apkrova“ (skirtukas , arba ;), antraštė neprivaloma
    private static async Task<string?> ItkeltiIsCsv(IFormFile failas, IntensyvumoDuomenys d)
    {
        if (failas.Length > DidziausiasCsvDydis) return "CSV failas per didelis.";
        using var reader = new StreamReader(failas.OpenReadStream());
        string? eilute;
        while ((eilute = await reader.ReadLineAsync()) != null)
        {
            eilute = eilute.Trim();
            if (eilute.Length == 0) continue;
            var dalys = eilute.Split(new[] { ',', ';' }, StringSplitOptions.TrimEntries);
            if (dalys.Length < 3) return "CSV eilutėje turi būti 3 reikšmės: trukmė, pulsas, apkrova.";
            if (!int.TryParse(dalys[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var trukme))
                continue; // antraštės eilutė
            if (!int.TryParse(dalys[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var pulsas) ||
                !int.TryParse(dalys[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var apkrova))
                return "CSV faile pulsas ir apkrova turi būti sveikieji skaičiai.";
            d.Trukme = trukme; d.Pulsas = pulsas; d.Apkrova = apkrova;
            return null;
        }
        return "CSV faile nerasta duomenų eilutės.";
    }

    // 10: apskaičiuoti intensyvumą. Pulsas ir apkrova suskirstomi į 3 klases (1–3), intensyvumas = jų vidurkis.
    private static IntensyvumoRezultatas Skaiciuoti(IntensyvumoDuomenys d, bool isCsv)
    {
        int pulsoKlase = d.Pulsas! < 110 ? 1 : d.Pulsas <= 140 ? 2 : 3;
        int apkrovosKlase = d.Apkrova! <= 3 ? 1 : d.Apkrova <= 6 ? 2 : 3;
        int klase = (int)Math.Round((pulsoKlase + apkrovosKlase) / 2.0, MidpointRounding.AwayFromZero);
        return new IntensyvumoRezultatas
        {
            Trukme = d.Trukme!.Value, Pulsas = d.Pulsas!.Value, Apkrova = d.Apkrova!.Value,
            Lygis = Treniruote.IntensyvumoLygiai[klase - 1],
            Kruvis = d.Trukme.Value * d.Apkrova.Value,
            IsCsv = isCsv
        };
    }
}
