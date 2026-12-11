using Microsoft.AspNetCore.Mvc;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers
{
    // „Sporto prekių valdiklis“ (4.1 pav.)
    public class SportoPrekiuController : Controller
    {
        // Sporto prekių sąrašo langas: sąrašas, filtravimas ir pasirinktos prekės informacija (3.8, 3.32 pav.).
        // Jei id = 0, prekė dar nepasirinkta.
        public IActionResult Perziura(string? kategorija, string? paieska, int id)
        {
            var prekes = DemoDuomenys.SportoPrekes.AsEnumerable();

            // Filtravimas pagal pasirinktą kategoriją
            if (!string.IsNullOrEmpty(kategorija))
            {
                prekes = prekes.Where(p => p.Kategorija.Equals(kategorija, StringComparison.OrdinalIgnoreCase));
            }

            // Paieška pagal pavadinimą arba gamintoją
            if (!string.IsNullOrEmpty(paieska))
            {
                prekes = prekes.Where(p => p.Pavadinimas.Contains(paieska, StringComparison.OrdinalIgnoreCase) ||
                                           p.Gamintojas.Contains(paieska, StringComparison.OrdinalIgnoreCase));
            }

            // Perduodame duomenis vaizdui (View) išlaikydami pasirinktus filtrus
            ViewBag.Kategorijos = DemoDuomenys.PrekiuKategorijos;
            ViewBag.EsamaKategorija = kategorija;
            ViewBag.EsamaPaieska = paieska;

            // Pasirinktos sporto prekės informacija, savybės ir pasiūlymai
            if (id != 0)
            {
                RodytiPasirinktaPreke(id);
            }

            return View("~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/SportoPrekiuSarasoLangas.cshtml", prekes.ToList());
        }

        // Suranda pasirinktą prekę ir jos savybes bei pasiūlymus.
        // Jei prekė nerasta, pateikiamas klaidos pranešimas.
        private void RodytiPasirinktaPreke(int id)
        {
            SportoPreke pasirinkta = null;
            foreach (SportoPreke preke in DemoDuomenys.SportoPrekes)
            {
                if (preke.Id == id)
                {
                    pasirinkta = preke;
                }
            }

            if (pasirinkta == null)
            {
                ViewBag.Klaida = "Sporto prekės duomenų rasti nepavyko.";
                return;
            }

            List<PrekesSavybe> savybes = new List<PrekesSavybe>();
            foreach (PrekesSavybe savybe in DemoDuomenys.Savybes)
            {
                if (savybe.PrekeId == id)
                {
                    savybes.Add(savybe);
                }
            }

            List<PrekesPasiulymas> pasiulymai = new List<PrekesPasiulymas>();
            foreach (PrekesPasiulymas pasiulymas in DemoDuomenys.Pasiulymai)
            {
                if (pasiulymas.PrekeId == id)
                {
                    pasiulymai.Add(pasiulymas);
                }
            }

            ViewBag.Pasirinkta = pasirinkta;
            ViewBag.PasirinktosSavybes = savybes;
            ViewBag.PasirinktosPasiulymai = pasiulymai;
        }

        public IActionResult Redaguoti(int id)
        {
            // Tikriname naudotojo rolę iš slapuko
            string? role = HttpContext.Session.GetString("Role");
            if (role != "Administratorius")
            {
                // Jei ne administratorius – nukreipiame atgal į sąrašą arba grąžiname klaidos puslapį
                return Unauthorized("Prieiga uždrausta. Redaguoti prekes gali tik Administratorius.");
            }

            var preke = DemoDuomenys.SportoPrekes.FirstOrDefault(p => p.Id == id);
            if (preke == null)
            {
                return NotFound();
            }

            return View("~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/SportoPrekesRedagavimoLangas.cshtml", preke);
        }

        // ----------------------------------------------------
        // REDAGAVIMAS (POST): Išsaugoti pakeitimus
        // ----------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Redaguoti(int id, SportoPreke preke)
        {
            // Tikriname naudotojo rolę iš slapuko ir POST užklausos metu (apsaugai nuo tiesioginių užklausų)
            string? role = HttpContext.Session.GetString("Role");
            if (role != "Administratorius")
            {
                return Unauthorized("Prieiga uždrausta. Redaguoti prekes gali tik Administratorius.");
            }

            var esamaPreke = DemoDuomenys.SportoPrekes.FirstOrDefault(p => p.Id == id);
            if (esamaPreke == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                // Atnaujinami duomenys demo sąraše
                esamaPreke.Pavadinimas = preke.Pavadinimas;
                esamaPreke.Gamintojas = preke.Gamintojas;
                esamaPreke.Modelis = preke.Modelis;
                esamaPreke.Aprasymas = preke.Aprasymas;
                esamaPreke.Kategorija = preke.Kategorija;

                return RedirectToAction(nameof(Perziura));
            }

            return View("~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/SportoPrekesRedagavimoLangas.cshtml", preke);
        }
        public IActionResult Istrinti(int id)
        {
            // Tikriname naudotojo rolę iš slapuko
            string? role = HttpContext.Session.GetString("Role");
            if (role != "Administratorius")
            {
                return Unauthorized("Prieiga uždrausta. Šalinti prekes gali tik Administratorius.");
            }

            var preke = DemoDuomenys.SportoPrekes.FirstOrDefault(p => p.Id == id);
            if (preke == null)
            {
                return NotFound();
            }

            return View("~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/SportoPrekesSalinimoLangas.cshtml", preke);
        }

        // ----------------------------------------------------
        // ŠALINIMAS (POST): Tikrasis prekės ištrynimas
        // ----------------------------------------------------
        [HttpPost, ActionName("Istrinti")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            // Tikriname naudotojo rolę iš slapuko ir POST užklausos metu
            string? role = HttpContext.Session.GetString("Role");
            if (role != "Administratorius")
            {
                return Unauthorized("Prieiga uždrausta. Šalinti prekes gali tik Administratorius.");
            }

            var preke = DemoDuomenys.SportoPrekes.FirstOrDefault(p => p.Id == id);
            if (preke != null)
            {
                DemoDuomenys.SportoPrekes.Remove(preke);
            }

            return RedirectToAction(nameof(Perziura));
        }
        public IActionResult Sukurti()
        {
            // Tikriname naudotojo rolę iš slapuko
            string? role = HttpContext.Session.GetString("Role");
            if (role != "Administratorius")
            {
                return Unauthorized("Prieiga uždrausta. Pridėti naujas prekes gali tik Administratorius.");
            }

            return View("~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/SportoPrekesDuomenuIvedimoLangas.cshtml");
        }

        // ----------------------------------------------------
        // SUKŪRIMAS (POST): Įrašyti naują prekę į demo sąrašą
        // ----------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Sukurti(SportoPreke preke)
        {
            // Tikriname naudotojo rolę iš slapuko ir POST užklausos metu
            string? role = HttpContext.Session.GetString("Role");
            if (role != "Administratorius")
            {
                return Unauthorized("Prieiga uždrausta. Pridėti naujas prekes gali tik Administratorius.");
            }

            if (ModelState.IsValid)
            {
                // Sugeneruojame naują ID demo sąrašui
                preke.Id = DemoDuomenys.SportoPrekes.Any() ? DemoDuomenys.SportoPrekes.Max(p => p.Id) + 1 : 1;
                DemoDuomenys.SportoPrekes.Add(preke);

                return RedirectToAction(nameof(Perziura));
            }

            return View("~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/SportoPrekesDuomenuIvedimoLangas.cshtml", preke);
        }
        public IActionResult PaieskosFiltrai()
        {
            ViewBag.Savybes = DemoDuomenys.Savybes;
            return View("~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/SportoPrekesFiltravimoKriterijuIvedimoLangas.cshtml");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult VykdytiFiltravima(string? savybesPavadinimas, double? minReiksme, double? maxReiksme)
        {
            var prekes = DemoDuomenys.SportoPrekes.AsEnumerable();

            if (!string.IsNullOrEmpty(savybesPavadinimas))
            {
                // Surandame prekės ID, kurios tenkina savybės kriterijus
                var atitinkanciuPrekiuId = DemoDuomenys.Savybes
                    .Where(s => s.Pavadinimas.Equals(savybesPavadinimas, StringComparison.OrdinalIgnoreCase))
                    .Where(s => (!minReiksme.HasValue || s.Reiksme >= minReiksme.Value) &&
                                (!maxReiksme.HasValue || s.Reiksme <= maxReiksme.Value))
                    .Select(s => s.PrekeId)
                    .ToList();

                // Atfiltruojame prekes
                prekes = prekes.Where(p => atitinkanciuPrekiuId.Contains(p.Id));
            }

            ViewBag.Kategorijos = DemoDuomenys.PrekiuKategorijos;
            ViewBag.FiltruotaPagalSavybe = savybesPavadinimas;

            return View("~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/SportoPrekiuSarasoLangas.cshtml", prekes.ToList());
        }
    }
}
