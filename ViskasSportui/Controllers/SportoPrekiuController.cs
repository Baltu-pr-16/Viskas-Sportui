using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers
{
    // „Sporto prekių valdiklis“: sporto prekės peržiūra, įtraukimas į katalogą,
    // informacijos redagavimas ir šalinimas (duomenų srautų diagrama „Sporto prekių ir kainų palyginimo posistemė“).
    // Duomenys skaitomi ir rašomi į DB lentelę „sporto_preke“.
    public class SportoPrekiuController : Controller
    {
        private const string SarasoLangas = "~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/SportoPrekiuSarasoLangas.cshtml";
        private const string FiltravimoLangas = "~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/SportoPrekesFiltravimoKriterijuIvedimoLangas.cshtml";
        private const string IvedimoLangas = "~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/SportoPrekesDuomenuIvedimoLangas.cshtml";
        private const string RedagavimoLangas = "~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/SportoPrekesRedagavimoLangas.cshtml";
        private const string SalinimoLangas = "~/Views/SportoPrekiuIrKainuPalyginimoPosisteme/SportoPrekesSalinimoLangas.cshtml";

        private readonly ViskasSportuiDb db;

        public SportoPrekiuController(ViskasSportuiDb db)
        {
            this.db = db;
        }

        // Sporto prekių sąrašo langas: sąrašas, filtravimas ir pasirinktos prekės informacija.
        // Filtrų reikšmės įvedamos Sporto prekės filtravimo kriterijų įvedimo lange. Jei id = 0, prekė nepasirinkta.
        public IActionResult Perziura(string paieska, string kategorija, int sportoSaka,
            string savybe, double? minReiksme, double? maxReiksme, int id)
        {
            IEnumerable<SportoPreke> prekes = db.SportoPrekes.Include(p => p.SportoSaka).ToList();

            // Paieška pagal pavadinimą, gamintoją arba modelį
            if (!string.IsNullOrWhiteSpace(paieska))
            {
                prekes = prekes.Where(p => p.Pavadinimas.Contains(paieska, StringComparison.OrdinalIgnoreCase) ||
                                           p.Gamintojas.Contains(paieska, StringComparison.OrdinalIgnoreCase) ||
                                           (p.Modelis ?? "").Contains(paieska, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(kategorija))
            {
                prekes = prekes.Where(p => p.Kategorija.Equals(kategorija, StringComparison.OrdinalIgnoreCase));
            }

            if (sportoSaka != 0)
            {
                prekes = prekes.Where(p => p.SportoSakaId == sportoSaka);
            }

            // Filtravimas pagal savybę ir jos reikšmės ribas
            if (!string.IsNullOrWhiteSpace(savybe))
            {
                List<int> atitinkanciuPrekiuId = new List<int>();
                foreach (PrekesSavybe prekesSavybe in db.PrekesSavybes.Where(s => s.Pavadinimas == savybe).ToList())
                {
                    if (TinkaReiksme(prekesSavybe.Reiksme, minReiksme, maxReiksme))
                    {
                        atitinkanciuPrekiuId.Add(prekesSavybe.PrekeId);
                    }
                }
                prekes = prekes.Where(p => atitinkanciuPrekiuId.Contains(p.Id));
            }

            // Pasirinktos sporto prekės informacija, savybės ir pasiūlymai
            if (id != 0)
            {
                RodytiPasirinktaPreke(id);
            }

            ViewBag.Paieska = paieska;
            ViewBag.Kategorija = kategorija;
            ViewBag.SportoSaka = sportoSaka;
            ViewBag.SportoSakosPavadinimas = sportoSaka != 0 ? db.SportoSakos.Find(sportoSaka)?.Pavadinimas : null;
            ViewBag.Savybe = savybe;
            ViewBag.MinReiksme = minReiksme;
            ViewBag.MaxReiksme = maxReiksme;
            ViewBag.Filtruota = !string.IsNullOrWhiteSpace(paieska) || !string.IsNullOrWhiteSpace(kategorija) ||
                                sportoSaka != 0 || !string.IsNullOrWhiteSpace(savybe);
            return View(SarasoLangas, prekes.OrderBy(p => p.Pavadinimas).ToList());
        }

        // Sporto prekės filtravimo kriterijų įvedimo langas
        public IActionResult PaieskosFiltrai()
        {
            ViewBag.Kategorijos = db.SportoPrekes.Select(p => p.Kategorija).Distinct().OrderBy(k => k).ToList();
            ViewBag.SportoSakos = db.SportoSakos.OrderBy(s => s.Pavadinimas).ToList();
            ViewBag.Savybes = db.PrekesSavybes
                .GroupBy(s => new { s.Pavadinimas, s.MatavimoVienetas })
                .Select(g => g.Key)
                .ToList()
                .Select(s => new PrekesSavybe { Pavadinimas = s.Pavadinimas, MatavimoVienetas = s.MatavimoVienetas })
                .OrderBy(s => s.Pavadinimas)
                .ToList();
            return View(FiltravimoLangas);
        }

        // Sporto prekės duomenų įvedimo langas (prekės įtraukimas į katalogą).
        // Langas pats parodo, kad funkcija prieinama tik administratoriui.
        public IActionResult Sukurti()
        {
            ParuostiFormosSarasus();
            return View(IvedimoLangas, new SportoPreke());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Sukurti(SportoPreke preke)
        {
            if (!ArAdministratorius())
            {
                return View(IvedimoLangas, preke);
            }

            TikrintiSportoSaka(preke);
            TikrintiSavybes(preke);
            if (ModelState.IsValid)
            {
                SportoPreke nauja = new SportoPreke
                {
                    // Lentelės „sporto_preke“ id neturi AUTO_INCREMENT, todėl naujas id = didžiausias + 1
                    Id = db.SportoPrekes.Any() ? db.SportoPrekes.Max(p => p.Id) + 1 : 1
                };
                PerkeltiDuomenis(preke, nauja);
                db.SportoPrekes.Add(nauja);
                IssaugotiSavybes(preke.Savybes, nauja);
                db.SaveChanges();
                ViewBag.Sekme = "Sporto prekė sėkmingai įtraukta į katalogą.";

                // Forma išvaloma kitai prekei įvesti
                ModelState.Clear();
                preke = new SportoPreke();
            }

            ParuostiFormosSarasus();
            return View(IvedimoLangas, preke);
        }

        // Sporto prekės redagavimo langas su esamais duomenimis
        public IActionResult Redaguoti(int id)
        {
            SportoPreke preke = db.SportoPrekes.Include(p => p.Savybes).FirstOrDefault(p => p.Id == id);
            if (preke == null)
            {
                ViewBag.Klaida = "Sporto prekės duomenų rasti nepavyko.";
            }
            ParuostiFormosSarasus();
            return View(RedagavimoLangas, preke);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Redaguoti(SportoPreke preke)
        {
            ParuostiFormosSarasus();
            if (!ArAdministratorius())
            {
                return View(RedagavimoLangas, preke);
            }

            SportoPreke esama = db.SportoPrekes.Include(p => p.Savybes).FirstOrDefault(p => p.Id == preke.Id);
            if (esama == null)
            {
                ViewBag.Klaida = "Sporto prekės duomenų rasti nepavyko.";
                return View(RedagavimoLangas, preke);
            }

            TikrintiSportoSaka(preke);
            TikrintiSavybes(preke);
            if (ModelState.IsValid)
            {
                PerkeltiDuomenis(preke, esama);
                IssaugotiSavybes(preke.Savybes, esama);
                db.SaveChanges();
                ViewBag.Sekme = "Sporto prekės informacija sėkmingai atnaujinta.";

                // Formoje rodomi išsaugoti duomenys (naujos savybės jau turi id)
                ModelState.Clear();
                preke = esama;
                ParuostiFormosSarasus();
            }

            return View(RedagavimoLangas, preke);
        }

        // Sporto prekės šalinimo langas
        public IActionResult Istrinti(int id)
        {
            SportoPreke preke = db.SportoPrekes.Include(p => p.SportoSaka).FirstOrDefault(p => p.Id == id);
            if (preke == null)
            {
                ViewBag.Klaida = "Sporto prekės duomenų rasti nepavyko.";
            }
            return View(SalinimoLangas, preke);
        }

        [HttpPost, ActionName("Istrinti")]
        [ValidateAntiForgeryToken]
        public IActionResult IstrintiPatvirtinta(int id)
        {
            SportoPreke preke = db.SportoPrekes.Include(p => p.SportoSaka).FirstOrDefault(p => p.Id == id);
            if (!ArAdministratorius())
            {
                return View(SalinimoLangas, preke);
            }

            if (preke == null)
            {
                ViewBag.Klaida = "Sporto prekės duomenų rasti nepavyko.";
                return View(SalinimoLangas, preke);
            }

            // Kartu šalinamos prekės savybės ir pasiūlymai (jie be prekės neturi prasmės, o FK neleistų šalinti)
            db.PrekesSavybes.RemoveRange(db.PrekesSavybes.Where(s => s.PrekeId == id));
            db.PrekesPasiulymai.RemoveRange(db.PrekesPasiulymai.Where(p => p.PrekeId == id));
            db.SportoPrekes.Remove(preke);
            db.SaveChanges();

            ViewBag.Sekme = "Sporto prekė „" + preke.Pavadinimas + "“ pašalinta iš katalogo.";
            ViewBag.Pasalinta = true;
            return View(SalinimoLangas, preke);
        }

        // Suranda pasirinktą prekę ir jos savybes bei pasiūlymus.
        // Jei prekė nerasta, pateikiamas klaidos pranešimas.
        private void RodytiPasirinktaPreke(int id)
        {
            SportoPreke pasirinkta = db.SportoPrekes.Include(p => p.SportoSaka).FirstOrDefault(p => p.Id == id);
            if (pasirinkta == null)
            {
                ViewBag.Klaida = "Sporto prekės duomenų rasti nepavyko.";
                return;
            }

            ViewBag.Pasirinkta = pasirinkta;
            ViewBag.PasirinktosSavybes = db.PrekesSavybes.Where(s => s.PrekeId == id).ToList();
            ViewBag.PasirinktosPasiulymai = db.PrekesPasiulymai
                .Include(p => p.Parduotuve)
                .Where(p => p.PrekeId == id)
                .OrderBy(p => p.Kaina)
                .ToList();
        }

        private bool ArAdministratorius()
        {
            return HttpContext.Session.GetString("Role") == "Administratorius";
        }

        // Prekė gali priklausyti tik esamai sporto šakai (šakų sąrašą tvarko kita posistemė)
        private void TikrintiSportoSaka(SportoPreke preke)
        {
            if (preke.SportoSakaId != 0 && !db.SportoSakos.Any(s => s.Id == preke.SportoSakaId))
            {
                ModelState.AddModelError(nameof(preke.SportoSakaId), "Pasirinkta sporto šaka nerasta.");
            }
        }

        // Visiškai tuščios savybių eilutės praleidžiamos. Užpildytoje eilutėje
        // privalomi pavadinimas ir reikšmė (DB stulpeliai NOT NULL).
        private void TikrintiSavybes(SportoPreke preke)
        {
            preke.Savybes = preke.Savybes.Where(s =>
                !string.IsNullOrWhiteSpace(s.Pavadinimas) ||
                !string.IsNullOrWhiteSpace(s.Reiksme) ||
                !string.IsNullOrWhiteSpace(s.MatavimoVienetas)).ToList();

            if (preke.Savybes.Any(s => string.IsNullOrWhiteSpace(s.Pavadinimas) || string.IsNullOrWhiteSpace(s.Reiksme)))
            {
                ModelState.AddModelError(nameof(preke.Savybes), "Nurodykite kiekvienos savybės pavadinimą ir reikšmę.");
            }

            bool kartojasi = preke.Savybes
                .Where(s => !string.IsNullOrWhiteSpace(s.Pavadinimas))
                .GroupBy(s => s.Pavadinimas.Trim(), StringComparer.OrdinalIgnoreCase)
                .Any(g => g.Count() > 1);
            if (kartojasi)
            {
                ModelState.AddModelError(nameof(preke.Savybes), "Ta pati savybė prekei nurodyta kelis kartus.");
            }
        }

        // Įrašo formoje įvestas savybes į lentelę „prekes_savybe“:
        // esamos atnaujinamos, naujos pridedamos, iš formos pašalintos – ištrinamos.
        private void IssaugotiSavybes(ICollection<PrekesSavybe> ivestos, SportoPreke irasas)
        {
            List<PrekesSavybe> esamos = irasas.Savybes.ToList();
            List<PrekesSavybe> katalogoSavybes = KatalogoSavybes(irasas.Id);
            db.PrekesSavybes.RemoveRange(esamos.Where(e => !ivestos.Any(s => s.Id == e.Id)));

            // Lentelės „prekes_savybe“ id neturi AUTO_INCREMENT, todėl naujas id = didžiausias + 1
            int kitasId = db.PrekesSavybes.Any() ? db.PrekesSavybes.Max(s => s.Id) + 1 : 1;
            foreach (PrekesSavybe ivesta in ivestos)
            {
                PrekesSavybe savybe = esamos.FirstOrDefault(e => e.Id == ivesta.Id);
                if (savybe == null)
                {
                    savybe = new PrekesSavybe { Id = kitasId++, PrekeId = irasas.Id };
                    db.PrekesSavybes.Add(savybe);
                }

                // Jei tokią savybę jau turi kita prekė, imamas jos pavadinimas („svoris“ įrašoma kaip „Svoris“)
                string pavadinimas = ivesta.Pavadinimas.Trim();
                PrekesSavybe katalogo = katalogoSavybes.FirstOrDefault(k =>
                    k.Pavadinimas.Equals(pavadinimas, StringComparison.OrdinalIgnoreCase));
                savybe.Pavadinimas = katalogo == null ? pavadinimas : katalogo.Pavadinimas;
                savybe.Reiksme = ivesta.Reiksme.Trim();
                savybe.MatavimoVienetas = string.IsNullOrWhiteSpace(ivesta.MatavimoVienetas) ? null : ivesta.MatavimoVienetas.Trim();
            }
        }

        // Perkelia formoje įvestus duomenis į DB įrašą
        private static void PerkeltiDuomenis(SportoPreke ivesta, SportoPreke irasas)
        {
            irasas.Pavadinimas = ivesta.Pavadinimas.Trim();
            irasas.Gamintojas = ivesta.Gamintojas.Trim();
            irasas.Modelis = string.IsNullOrWhiteSpace(ivesta.Modelis) ? null : ivesta.Modelis.Trim();
            irasas.Aprasymas = string.IsNullOrWhiteSpace(ivesta.Aprasymas) ? null : ivesta.Aprasymas.Trim();
            irasas.Kategorija = ivesta.Kategorija.Trim();
            irasas.SportoSakaId = ivesta.SportoSakaId;
        }

        // Sąrašai prekės formai: sporto šakos ir kataloge jau naudojamos savybės
        private void ParuostiFormosSarasus()
        {
            ViewBag.SportoSakos = SportoSakos();
            ViewBag.KatalogoSavybes = KatalogoSavybes();
        }

        // Kataloge jau naudojamos savybės: kiekvienas pavadinimas vieną kartą, su dažniausiu matavimo vienetu
        private List<PrekesSavybe> KatalogoSavybes(int isskyrusPreke = 0)
        {
            return db.PrekesSavybes
                .Where(s => s.PrekeId != isskyrusPreke)
                .Select(s => new { s.Pavadinimas, s.MatavimoVienetas })
                .ToList()
                .GroupBy(s => s.Pavadinimas, StringComparer.OrdinalIgnoreCase)
                .Select(g => new PrekesSavybe
                {
                    Pavadinimas = g.First().Pavadinimas,
                    MatavimoVienetas = g.GroupBy(s => s.MatavimoVienetas).OrderByDescending(v => v.Count()).First().Key
                })
                .OrderBy(s => s.Pavadinimas)
                .ToList();
        }

        private List<SportoSaka> SportoSakos()
        {
            return db.SportoSakos.OrderBy(s => s.Pavadinimas).ToList();
        }

        // Savybės reikšmė saugoma tekstu; ribos taikomos tik skaitinėms reikšmėms
        private static bool TinkaReiksme(string reiksme, double? min, double? max)
        {
            if (!min.HasValue && !max.HasValue)
            {
                return true;
            }

            if (!double.TryParse((reiksme ?? "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double skaicius))
            {
                return false;
            }

            return (!min.HasValue || skaicius >= min.Value) && (!max.HasValue || skaicius <= max.Value);
        }
    }
}
