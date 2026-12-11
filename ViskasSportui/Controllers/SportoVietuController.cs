using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Sporto vietų valdiklis“ (analizės diagramos 3.26–3.30, architektūra 4.1 pav.).
// Duomenys skaitomi ir rašomi į DB lentelę „sporto_vieta“.
// Su kelių grafu ir maršrutais dirba „Maršrutų sudarymo valdiklis“, kurį šis valdiklis kviečia.
public class SportoVietuController : Controller
{
    private ViskasSportuiDb db;

    // DB objektą valdikliui perduoda ASP.NET (užregistruotas Program.cs)
    public SportoVietuController(ViskasSportuiDb db)
    {
        this.db = db;
    }

    // Sporto vietų peržiūros langas: sąrašas, filtravimas ir pasirinktos vietos informacija (3.3 pav.).
    // Jei id = 0, sporto vieta dar nepasirinkta.
    public IActionResult Perziura(string pavadinimas, string tipas, int id)
    {
        List<SportoVieta> visosVietos = db.SportoVietos.ToList();

        // Atrenkamos vietos, atitinkančios filtrą. Tuščias filtro laukas reiškia „bet koks“.
        List<SportoVieta> vietos = new List<SportoVieta>();
        foreach (SportoVieta vieta in visosVietos)
        {
            // Pavadinimas tinka, jei jame yra įvestas tekstas (didžiosios ir mažosios raidės nesvarbu)
            bool tinkaPavadinimas = true;
            if (!string.IsNullOrWhiteSpace(pavadinimas))
            {
                tinkaPavadinimas = vieta.Pavadinimas.ToLower().Contains(pavadinimas.ToLower());
            }

            // Tipas tinka, jei sutampa su pasirinktu
            bool tinkaTipas = true;
            if (!string.IsNullOrWhiteSpace(tipas))
            {
                tinkaTipas = vieta.Tipas == tipas;
            }

            if (tinkaPavadinimas && tinkaTipas)
            {
                vietos.Add(vieta);
            }
        }

        // Pasirinktos sporto vietos informacija
        if (id != 0)
        {
            SportoVieta pasirinkta = db.SportoVietos.Find(id);
            if (pasirinkta == null)
            {
                ViewBag.Klaida = "Sporto vietos duomenų rasti nepavyko.";
            }
            ViewBag.Pasirinkta = pasirinkta;
        }

        ViewBag.Pavadinimas = pavadinimas;
        ViewBag.Tipas = tipas;
        ViewBag.Tipai = Tipai(visosVietos);
        return View("~/Views/SportoVietuIrMarsrutuPosisteme/SportoVietuPerziurosLangas.cshtml", vietos);
    }

    // Sporto vietos įvedimo langas (3.4 pav.).
    // Langas pats parodo, kad funkcija prieinama tik administratoriui.
    public IActionResult Ivesti()
    {
        return View("~/Views/SportoVietuIrMarsrutuPosisteme/SportoVietosIvedimoLangas.cshtml", new SportoVieta());
    }

    [HttpPost]
    public IActionResult Ivesti(SportoVieta vieta)
    {
        // Įvesti gali tik administratorius. Kitiems langas parodo, kad funkcija neprieinama.
        if (HttpContext.Session.GetString("Role") != "Administratorius")
        {
            return View("~/Views/SportoVietuIrMarsrutuPosisteme/SportoVietosIvedimoLangas.cshtml", vieta);
        }

        // Tikrinami įvesti duomenys
        string klaida = TikrintiDuomenis(vieta);
        if (klaida != null)
        {
            ViewBag.Klaida = klaida;
        }
        else
        {
            // Išsaugoma nauja sporto vieta.
            // Id = 0 reiškia „naujas įrašas“: tikrą id suteiks DB (AUTO_INCREMENT).
            vieta.Id = 0;
            db.SportoVietos.Add(vieta);
            db.SaveChanges();
            ViewBag.Sekme = "Sporto vieta sėkmingai įvesta.";

            // Forma išvaloma kitai vietai įvesti
            ModelState.Clear();
            vieta = new SportoVieta();
        }

        return View("~/Views/SportoVietuIrMarsrutuPosisteme/SportoVietosIvedimoLangas.cshtml", vieta);
    }

    // Sporto vietos redagavimo forma su esamais duomenimis (3.5 pav.)
    public IActionResult Redaguoti(int id)
    {
        SportoVieta vieta = db.SportoVietos.Find(id);
        if (vieta == null)
        {
            ViewBag.Klaida = "Sporto vietos duomenų rasti nepavyko.";
        }
        return View("~/Views/SportoVietuIrMarsrutuPosisteme/SportoVietosRedagavimoForma.cshtml", vieta);
    }

    [HttpPost]
    public IActionResult Redaguoti(SportoVieta vieta)
    {
        // Redaguoti gali tik administratorius. Kitiems langas parodo, kad funkcija neprieinama.
        if (HttpContext.Session.GetString("Role") != "Administratorius")
        {
            return View("~/Views/SportoVietuIrMarsrutuPosisteme/SportoVietosRedagavimoForma.cshtml", vieta);
        }

        // Randama redaguojama sporto vieta ir tikrinami pakeisti duomenys
        SportoVieta esama = db.SportoVietos.Find(vieta.Id);
        if (esama == null)
        {
            ViewBag.Klaida = "Sporto vietos duomenų rasti nepavyko.";
            return View("~/Views/SportoVietuIrMarsrutuPosisteme/SportoVietosRedagavimoForma.cshtml", vieta);
        }

        string klaida = TikrintiDuomenis(vieta);
        if (klaida != null)
        {
            ViewBag.Klaida = klaida;
        }
        else
        {
            // Išsaugomi sporto vietos pakeitimai
            esama.Pavadinimas = vieta.Pavadinimas;
            esama.Aprasymas = vieta.Aprasymas;
            esama.Adresas = vieta.Adresas;
            esama.Platuma = vieta.Platuma;
            esama.Ilguma = vieta.Ilguma;
            esama.Tipas = vieta.Tipas;
            db.SaveChanges();
            ViewBag.Sekme = "Sporto vieta sėkmingai paredaguota.";
        }

        return View("~/Views/SportoVietuIrMarsrutuPosisteme/SportoVietosRedagavimoForma.cshtml", vieta);
    }

    // Sporto vietos šalinimo patvirtinimo langas (3.2 pav.)
    public IActionResult Salinti(int id)
    {
        SportoVieta vieta = db.SportoVietos.Find(id);
        if (vieta == null)
        {
            ViewBag.Klaida = "Sporto vietos duomenų rasti nepavyko.";
        }
        return View("~/Views/SportoVietuIrMarsrutuPosisteme/SportoVietosSalinimoPatvirtinimoLangas.cshtml", vieta);
    }

    // Šalinimas, kai šalinimo patvirtinimo lange paspaudžiamas „Patvirtinti“ (3.2 pav.).
    // Rezultatas parodomas tame pačiame šalinimo patvirtinimo lange (3.49 pav.).
    // Langui perduodama null vieta, todėl jis rodo tik pranešimą, be šalinimo klausimo.
    [HttpPost]
    public IActionResult SalintiPatvirtinta(int id)
    {
        // Šalinti gali tik administratorius. Kitiems langas parodo, kad funkcija neprieinama.
        if (HttpContext.Session.GetString("Role") != "Administratorius")
        {
            return View("~/Views/SportoVietuIrMarsrutuPosisteme/SportoVietosSalinimoPatvirtinimoLangas.cshtml", null);
        }

        SportoVieta vieta = db.SportoVietos.Find(id);
        if (vieta == null)
        {
            ViewBag.Klaida = "Sporto vietos pašalinti nepavyko.";
            return View("~/Views/SportoVietuIrMarsrutuPosisteme/SportoVietosSalinimoPatvirtinimoLangas.cshtml", null);
        }

        try
        {
            // Į vietą vedančius maršrutus pašalina Maršrutų sudarymo valdiklis,
            // nes tik jis dirba su maršrutais (3.30 pav.)
            MarsrutuSudarymoController marsrutuSudarymas = new MarsrutuSudarymoController(db);
            marsrutuSudarymas.SalintiVietosMarsrutus(vieta);

            db.SportoVietos.Remove(vieta);
            db.SaveChanges();
            ViewBag.Sekme = "Sporto vieta sėkmingai pašalinta.";
        }
        catch (Exception)
        {
            ViewBag.Klaida = "Sporto vietos pašalinti nepavyko.";
        }
        return View("~/Views/SportoVietuIrMarsrutuPosisteme/SportoVietosSalinimoPatvirtinimoLangas.cshtml", null);
    }

    // Vietos parinkimo ir maršruto sudarymo langas: pradžios taško ir kriterijų įvedimo forma (3.6 pav.)
    public IActionResult Marsrutas()
    {
        ViewBag.Prioritetas = "atstumas";

        // Maršrutų sudarymo valdiklis (sukuriant nuskaitomas kelių grafas žemėlapiui)
        MarsrutuSudarymoController marsrutuSudarymas = new MarsrutuSudarymoController(db);
        return MarsrutoLangas(new List<MarsrutoRezultatas>(), marsrutuSudarymas);
    }

    // Vietos parinkimas ir maršruto sudarymas (3.6 pav., 3.30 pav.)
    [HttpPost]
    public IActionResult Marsrutas(double? pradziosPlatuma, double? pradziosIlguma, string tipas, string prioritetas)
    {
        // Įvesti duomenys paliekami formoje
        ViewBag.PradziosPlatuma = pradziosPlatuma;
        ViewBag.PradziosIlguma = pradziosIlguma;
        ViewBag.Tipas = tipas;
        ViewBag.Prioritetas = prioritetas;

        List<MarsrutoRezultatas> rezultatai = new List<MarsrutoRezultatas>();

        // Maršrutų sudarymo valdiklis (sukuriant nuskaitomas kelių grafas)
        MarsrutuSudarymoController marsrutuSudarymas = new MarsrutuSudarymoController(db);

        // 4. Tikrinami įvesti duomenys:
        //    abi koordinatės įvestos, yra leistinose ribose ir pradžios taškas yra prie kelių tinklo
        string klaida = null;
        if (pradziosPlatuma == null || pradziosIlguma == null)
        {
            klaida = "Duomenys neteisingi: nurodykite pradžios taško platumą (−90…90) ir ilgumą (−180…180) arba spustelėkite žemėlapį.";
        }
        else if (pradziosPlatuma < -90 || pradziosPlatuma > 90)
        {
            klaida = "Duomenys neteisingi: nurodykite pradžios taško platumą (−90…90) ir ilgumą (−180…180) arba spustelėkite žemėlapį.";
        }
        else if (pradziosIlguma < -180 || pradziosIlguma > 180)
        {
            klaida = "Duomenys neteisingi: nurodykite pradžios taško platumą (−90…90) ir ilgumą (−180…180) arba spustelėkite žemėlapį.";
        }
        else if (marsrutuSudarymas.AtstumasIkiKeliuTinklo(pradziosPlatuma.Value, pradziosIlguma.Value) > MarsrutuSudarymoController.DidziausiasAtstumasIkiKelio)
        {
            klaida = "Duomenys neteisingi: pradžios taškas per toli nuo kelių tinklo (daugiau nei 1 km). Pasirinkite tašką žemėlapyje.";
        }

        if (klaida != null)
        {
            ViewBag.Klaida = klaida;
            return MarsrutoLangas(rezultatai, marsrutuSudarymas);
        }

        // 5. Apskaičiuojami trumpiausi atstumai kelių grafe
        marsrutuSudarymas.ApskaiciuotiTrumpiausiusAtstumus(pradziosPlatuma.Value, pradziosIlguma.Value);

        // 6. Atrenkamos kriterijus atitinkančios ir kelių grafe pasiekiamos sporto vietos
        List<SportoVieta> tinkamos = new List<SportoVieta>();
        Dictionary<int, double> atstumai = new Dictionary<int, double>();
        foreach (SportoVieta vieta in db.SportoVietos.ToList())
        {
            bool tinkaTipas = true;
            if (!string.IsNullOrWhiteSpace(tipas))
            {
                tinkaTipas = vieta.Tipas == tipas;
            }

            // Atstumas -1 reiškia, kad iki vietos kelių grafe nueiti negalima
            double atstumas = marsrutuSudarymas.AtstumasIkiVietos(vieta);
            if (tinkaTipas && atstumas >= 0)
            {
                tinkamos.Add(vieta);
                atstumai[vieta.Id] = atstumas;
            }
        }

        if (tinkamos.Count == 0)
        {
            ViewBag.Klaida = "Tinkamų sporto vietų nerasta.";
            return MarsrutoLangas(rezultatai, marsrutuSudarymas);
        }

        // 7. Sporto vietos surikiuojamos pagal pasirinktą prioritetą
        Rikiuoti(tinkamos, atstumai, prioritetas);

        // 8–9. Nustatomos kelio atkarpos ir sudaromi maršrutai iki parinktų vietų
        foreach (SportoVieta vieta in tinkamos)
        {
            rezultatai.Add(marsrutuSudarymas.SudarytiMarsruta(vieta));
        }

        // 10. Pateikiamos parinktos sporto vietos ir maršrutai
        return MarsrutoLangas(rezultatai, marsrutuSudarymas);
    }

    // ---------- Pagalbiniai metodai ----------

    // Vietos parinkimo ir maršruto sudarymo langas su žemėlapio duomenimis.
    // Kelių grafą žemėlapiui pateikia Maršrutų sudarymo valdiklis (3.30 pav.).
    private IActionResult MarsrutoLangas(List<MarsrutoRezultatas> rezultatai, MarsrutuSudarymoController marsrutuSudarymas)
    {
        List<SportoVieta> vietos = db.SportoVietos.ToList();
        ViewBag.Tipai = Tipai(vietos);
        ViewBag.Vietos = vietos;
        ViewBag.KelioMazgai = marsrutuSudarymas.KelioMazgai();
        ViewBag.KelioAtkarpos = marsrutuSudarymas.KelioAtkarpos();
        return View("~/Views/SportoVietuIrMarsrutuPosisteme/VietosParinkimoIrMarsrutoSudarymoLangas.cshtml", rezultatai);
    }

    // Rikiavimas išrinkimo būdu (selection sort):
    // kiekvienai pozicijai i ieškoma „mažiausia“ vieta tarp likusių ir sukeičiama su i-ąja.
    // Prioritetas „pavadinimas“ – pagal lietuvišką abėcėlę, kitu atveju – artimiausios pirmiau.
    private void Rikiuoti(List<SportoVieta> vietos, Dictionary<int, double> atstumai, string prioritetas)
    {
        CultureInfo lietuviu = new CultureInfo("lt-LT");
        for (int i = 0; i < vietos.Count; i = i + 1)
        {
            int maziausia = i;
            for (int j = i + 1; j < vietos.Count; j = j + 1)
            {
                if (prioritetas == "pavadinimas")
                {
                    // string.Compare grąžina neigiamą skaičių, jei pirmas tekstas abėcėlėje eina anksčiau
                    // (false – didžiosios ir mažosios raidės nėra ignoruojamos)
                    int palyginimas = string.Compare(vietos[j].Pavadinimas, vietos[maziausia].Pavadinimas, false, lietuviu);
                    if (palyginimas < 0)
                    {
                        maziausia = j;
                    }
                }
                else
                {
                    if (atstumai[vietos[j].Id] < atstumai[vietos[maziausia].Id])
                    {
                        maziausia = j;
                    }
                }
            }

            // Rasta mažiausia vieta sukeičiama su vieta i pozicijoje
            SportoVieta laikina = vietos[i];
            vietos[i] = vietos[maziausia];
            vietos[maziausia] = laikina;
        }
    }

    // Tikrina sporto vietos duomenis pagal DB lentelės „sporto_vieta“ apribojimus.
    // Grąžina klaidos pranešimą arba null, jei duomenys teisingi.
    private string TikrintiDuomenis(SportoVieta vieta)
    {
        // Kai ASP.NET iš formos užpildo SportoVieta objektą ir platumos ar ilgumos
        // nepavyksta paversti skaičiumi (laukas tuščias ar įvestas tekstas),
        // klaidą jis įrašo į ModelState. Tada ModelState.IsValid yra false.
        if (!ModelState.IsValid)
        {
            return "Duomenys neteisingi: platuma ir ilguma turi būti skaičiai.";
        }
        if (string.IsNullOrWhiteSpace(vieta.Pavadinimas) || string.IsNullOrWhiteSpace(vieta.Adresas)
            || string.IsNullOrWhiteSpace(vieta.Tipas))
        {
            return "Duomenys neteisingi: įveskite pavadinimą, adresą ir tipą.";
        }
        if (vieta.Pavadinimas.Length > 150 || vieta.Adresas.Length > 255 || vieta.Tipas.Length > 100)
        {
            return "Duomenys neteisingi: pavadinimas gali būti iki 150, adresas – iki 255, tipas – iki 100 simbolių.";
        }
        if (vieta.Platuma < -90 || vieta.Platuma > 90 || vieta.Ilguma < -180 || vieta.Ilguma > 180)
        {
            return "Duomenys neteisingi: platuma turi būti nuo −90 iki 90, ilguma – nuo −180 iki 180.";
        }
        return null;
    }

    // Skirtingi sporto vietų tipai peržiūros ir maršruto langų filtrams
    private List<string> Tipai(List<SportoVieta> vietos)
    {
        List<string> tipai = new List<string>();
        foreach (SportoVieta vieta in vietos)
        {
            if (!tipai.Contains(vieta.Tipas))
            {
                tipai.Add(vieta.Tipas);
            }
        }
        tipai.Sort();
        return tipai;
    }
}
