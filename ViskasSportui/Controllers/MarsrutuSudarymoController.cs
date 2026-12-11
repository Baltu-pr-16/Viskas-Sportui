using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Maršrutų sudarymo valdiklis“ (3.30, 4.1 pav.).
// Naudoja esybes „Kelio mazgas“, „Kelio atkarpa“ ir „Maršrutas“.
//
// Šis valdiklis neturi savo langų: jį sukuria ir kviečia „Sporto vietų valdiklis“.
// [NonController] reiškia, kad ASP.NET jo nelaiko puslapių valdikliu,
// todėl naršyklėje adresu jo atidaryti negalima.
//
// Metodai kviečiami tokia tvarka (kaip 3.6 pav. sekų diagramoje):
//   0. AtstumasIkiKeliuTinklo – tikrinant įvestą pradžios tašką;
//   1. ApskaiciuotiTrumpiausiusAtstumus – vieną kartą, nuo pradžios taško;
//   2. AtstumasIkiVietos – kiekvienai sporto vietai, kad būtų galima atrinkti ir surikiuoti;
//   3. SudarytiMarsruta – kiekvienai parinktai sporto vietai.
// KelioMazgai ir KelioAtkarpos grąžina kelių grafą žemėlapiui nupiešti,
// o SalintiVietosMarsrutus kviečiamas šalinant sporto vietą.
[NonController]
public class MarsrutuSudarymoController
{
    // Kiek toliausiai (km) nuo artimiausio kelio mazgo gali būti pradžios taškas ar sporto vieta.
    // Toliau esantys taškai laikomi nepasiekiamais kelių tinklu.
    public const double DidziausiasAtstumasIkiKelio = 1.0;

    private ViskasSportuiDb db;

    // Kelių grafas, nuskaitytas iš DB
    private List<KelioMazgas> mazgai = new List<KelioMazgas>();
    private List<KelioAtkarpa> atkarpos = new List<KelioAtkarpa>();

    // Kiekvieno mazgo atkarpos: mazgoAtkarpos[mazgo id] = atkarpos, kurios jame prasideda arba baigiasi.
    // Sudaroma vieną kartą, kad ieškant mazgo kaimynų nereikėtų peržiūrėti visų atkarpų.
    private Dictionary<int, List<KelioAtkarpa>> mazgoAtkarpos = new Dictionary<int, List<KelioAtkarpa>>();

    // Pradžios taškas ir jam artimiausias kelio mazgas
    private double pradziosPlatuma;
    private double pradziosIlguma;
    private KelioMazgas pradziosMazgas;

    // Trumpiausias žinomas atstumas (km) nuo pradžios mazgo iki mazgo: atstumai[mazgo id] = km
    private Dictionary<int, double> atstumai = new Dictionary<int, double>();

    // Kuria atkarpa trumpiausiu keliu ateinama į mazgą: atejimoAtkarpos[mazgo id] = atkarpa.
    // Iš šių atkarpų vėliau atkuriamas maršrutas.
    private Dictionary<int, KelioAtkarpa> atejimoAtkarpos = new Dictionary<int, KelioAtkarpa>();

    // Sukuriant valdiklį iš DB nuskaitomas kelių grafas
    public MarsrutuSudarymoController(ViskasSportuiDb db)
    {
        this.db = db;
        mazgai = db.KelioMazgai.ToList();
        atkarpos = db.KelioAtkarpos.ToList();

        foreach (KelioMazgas mazgas in mazgai)
        {
            mazgoAtkarpos[mazgas.Id] = new List<KelioAtkarpa>();
        }
        foreach (KelioAtkarpa atkarpa in atkarpos)
        {
            mazgoAtkarpos[atkarpa.FkPradziosMazgas].Add(atkarpa);
            mazgoAtkarpos[atkarpa.FkPabaigosMazgas].Add(atkarpa);
        }
    }

    // 3.6 pav., 4 žingsnis (dalis): kiek kilometrų nuo taško iki artimiausio kelio mazgo.
    // Jei kelių grafas tuščias, grąžinama -1.
    public double AtstumasIkiKeliuTinklo(double platuma, double ilguma)
    {
        KelioMazgas mazgas = ArtimiausiasMazgas(platuma, ilguma);
        if (mazgas == null)
        {
            return -1;
        }
        return AtstumasKm(platuma, ilguma, mazgas.Platuma, mazgas.Ilguma);
    }

    // 3.6 pav., 5 žingsnis: „Apskaičiuoti trumpiausius atstumus kelių grafe“.
    // Naudojamas Dijkstros algoritmas:
    //   - pradžios mazgo atstumas 0, jis pirmasis „laukiantis“ mazgas;
    //   - kaskart iš laukiančių imamas artimiausias mazgas (jo atstumas jau galutinis);
    //   - per jį patikslinami kaimyninių mazgų atstumai, pasiekti kaimynai tampa laukiančiais;
    //   - kartojama, kol laukiančių mazgų nelieka.
    public void ApskaiciuotiTrumpiausiusAtstumus(double platuma, double ilguma)
    {
        pradziosPlatuma = platuma;
        pradziosIlguma = ilguma;

        pradziosMazgas = ArtimiausiasMazgas(platuma, ilguma);
        if (pradziosMazgas == null)
        {
            // Kelių grafas tuščias: nė vienas mazgas nepasiekiamas
            return;
        }
        atstumai[pradziosMazgas.Id] = 0;

        // Laukiantys mazgai: jau pasiekti, bet dar neapdoroti.
        // HashSet – rinkinys, į kurį greitai pridedama ir iš kurio greitai pašalinama.
        HashSet<int> laukiantys = new HashSet<int>();
        laukiantys.Add(pradziosMazgas.Id);

        while (laukiantys.Count > 0)
        {
            int dabartinis = ArtimiausiasLaukiantisMazgas(laukiantys);
            laukiantys.Remove(dabartinis);
            PatikslintiKaimynuAtstumus(dabartinis, laukiantys);
        }
    }

    // Trumpiausias atstumas kelių grafe iki sporto vietos (iki jai artimiausio mazgo).
    // Jei vieta nepasiekiama, grąžinama -1.
    public double AtstumasIkiVietos(SportoVieta vieta)
    {
        KelioMazgas mazgas = ArtimiausiasMazgas(vieta.Platuma, vieta.Ilguma);
        if (mazgas == null)
        {
            return -1;
        }

        // Vieta per toli nuo kelių tinklo
        if (AtstumasKm(vieta.Platuma, vieta.Ilguma, mazgas.Platuma, mazgas.Ilguma) > DidziausiasAtstumasIkiKelio)
        {
            return -1;
        }

        // Iki vietos mazgo kelių grafe nueiti negalima
        if (!atstumai.ContainsKey(mazgas.Id))
        {
            return -1;
        }
        return atstumai[mazgas.Id];
    }

    // 3.6 pav., 8–9 žingsniai: „Nustatyti trumpiausių kelių atkarpas pagal kelio mazgus“
    // ir „Sudaryti trumpiausius maršrutus iki parinktų sporto vietų“. Maršrutas išsaugomas DB.
    public MarsrutoRezultatas SudarytiMarsruta(SportoVieta vieta)
    {
        KelioMazgas tikslas = ArtimiausiasMazgas(vieta.Platuma, vieta.Ilguma);

        // Kelias atkuriamas einant atgal: nuo tikslo mazgo iki pradžios mazgo.
        // Kiekviena rasta atkarpa įterpiama į sąrašo pradžią, todėl sąrašas
        // gaunamas teisinga tvarka – nuo pradžios iki tikslo.
        List<KelioAtkarpa> kelias = new List<KelioAtkarpa>();
        int mazgoId = tikslas.Id;
        while (mazgoId != pradziosMazgas.Id)
        {
            KelioAtkarpa atkarpa = atejimoAtkarpos[mazgoId];
            kelias.Insert(0, atkarpa);
            mazgoId = KitasAtkarposGalas(atkarpa, mazgoId);
        }

        Marsrutas marsrutas = new Marsrutas();
        marsrutas.PradziosPlatuma = pradziosPlatuma;
        marsrutas.PradziosIlguma = pradziosIlguma;
        marsrutas.BendrasAtstumas = atstumai[tikslas.Id];
        marsrutas.SudarymoData = DateTime.Today;
        marsrutas.FkSportoVieta = vieta.Id;

        // Pagal esybių modelį maršrutas sudarytas iš bent vienos kelio atkarpos (1..*).
        // Jei pradžios taškas prie pat sporto vietos, kelio nereikia ir maršrutas neišsaugomas.
        if (kelias.Count > 0)
        {
            // Maršrutas ir jo atkarpos įrašomi vienoje transakcijoje: arba visi įrašai, arba nė vienas.
            // Be to, DB pakeitimus į diską įrašo vieną kartą (per Commit), o ne po kiekvieno sakinio – taip greičiau.
            using (IDbContextTransaction transakcija = db.Database.BeginTransaction())
            {
                db.Marsrutai.Add(marsrutas);
                db.SaveChanges();

                // Ryšys „sudarytas iš“ saugomas tarpinėje lentelėje „marsruto_kelio_atkarpos“.
                // Jai atskiros klasės nėra, todėl eilutės įrašomos SQL sakiniu.
                // {atkarpa.Id} ir {marsrutas.Id} EF perduoda kaip parametrus, o ne įklijuoja į tekstą,
                // todėl SQL injekcijos pavojaus nėra.
                foreach (KelioAtkarpa atkarpa in kelias)
                {
                    db.Database.ExecuteSql($"INSERT INTO marsruto_kelio_atkarpos(fk_kelio_atkarpa, fk_marsrutas) VALUES ({atkarpa.Id}, {marsrutas.Id})");
                }

                transakcija.Commit();
            }
        }

        MarsrutoRezultatas rezultatas = new MarsrutoRezultatas();
        rezultatas.Vieta = vieta;
        rezultatas.Marsrutas = marsrutas;
        rezultatas.KelioAtkarpos = kelias;
        rezultatas.PradziosMazgas = pradziosMazgas;
        rezultatas.VietosMazgas = tikslas;
        return rezultatas;
    }

    // Kelio mazgai žemėlapiui nupiešti (nuskaityti sukuriant valdiklį)
    public List<KelioMazgas> KelioMazgai()
    {
        return mazgai;
    }

    // Kelio atkarpos žemėlapiui nupiešti (nuskaitytos sukuriant valdiklį)
    public List<KelioAtkarpa> KelioAtkarpos()
    {
        return atkarpos;
    }

    // Šalinant sporto vietą (3.2 pav.) pašalinami ir į ją vedantys maršrutai.
    // Maršrutas be vietos neturi prasmės, be to DB neleistų pašalinti vietos,
    // nes lentelėje „marsrutas“ yra išorinis raktas į ją (veda_i).
    public void SalintiVietosMarsrutus(SportoVieta vieta)
    {
        // Pirmiausia šalinamos maršrutų atkarpų eilutės, tada patys maršrutai.
        // {vieta.Id} EF perduoda kaip parametrą, todėl SQL injekcijos pavojaus nėra.
        db.Database.ExecuteSql($"DELETE FROM marsruto_kelio_atkarpos WHERE fk_marsrutas IN (SELECT id FROM marsrutas WHERE fk_sporto_vieta = {vieta.Id})");
        db.Database.ExecuteSql($"DELETE FROM marsrutas WHERE fk_sporto_vieta = {vieta.Id}");
    }

    // ---------- Pagalbiniai metodai ----------

    // Dijkstros algoritmo žingsnis: iš laukiančių mazgų randamas tas, iki kurio atstumas mažiausias
    private int ArtimiausiasLaukiantisMazgas(HashSet<int> laukiantys)
    {
        int artimiausias = -1;
        double maziausiasAtstumas = double.MaxValue;
        foreach (int mazgoId in laukiantys)
        {
            if (atstumai[mazgoId] < maziausiasAtstumas)
            {
                artimiausias = mazgoId;
                maziausiasAtstumas = atstumai[mazgoId];
            }
        }
        return artimiausias;
    }

    // Dijkstros algoritmo žingsnis: per nurodytą mazgą patikslinami kaimyninių mazgų atstumai.
    // Jei per šį mazgą iki kaimyno gaunasi trumpiau nei buvo žinoma, atstumas pakeičiamas
    // ir kaimynas įtraukiamas į laukiančius. Jau apdoroto mazgo atstumas nebesumažėja,
    // todėl jis į laukiančius nebegrįžta.
    private void PatikslintiKaimynuAtstumus(int mazgoId, HashSet<int> laukiantys)
    {
        // Atkarpa laikoma dvikrype: ja galima eiti abiem kryptimis
        foreach (KelioAtkarpa atkarpa in mazgoAtkarpos[mazgoId])
        {
            int kaimynas = KitasAtkarposGalas(atkarpa, mazgoId);
            double naujasAtstumas = atstumai[mazgoId] + atkarpa.Atstumas;

            if (!atstumai.ContainsKey(kaimynas))
            {
                // Kaimynas pasiektas pirmą kartą
                atstumai[kaimynas] = naujasAtstumas;
                atejimoAtkarpos[kaimynas] = atkarpa;
                laukiantys.Add(kaimynas);
            }
            else if (naujasAtstumas < atstumai[kaimynas])
            {
                // Rastas trumpesnis kelias iki kaimyno
                atstumai[kaimynas] = naujasAtstumas;
                atejimoAtkarpos[kaimynas] = atkarpa;
                laukiantys.Add(kaimynas);
            }
        }
    }

    // Grąžina kitą atkarpos galą: jei stovime atkarpos pradžioje – jos pabaigą, ir atvirkščiai
    private int KitasAtkarposGalas(KelioAtkarpa atkarpa, int mazgoId)
    {
        if (atkarpa.FkPradziosMazgas == mazgoId)
        {
            return atkarpa.FkPabaigosMazgas;
        }
        else
        {
            return atkarpa.FkPradziosMazgas;
        }
    }

    // Kelio mazgas, esantis arčiausiai nurodytų koordinačių. Jei mazgų nėra, grąžinama null.
    private KelioMazgas ArtimiausiasMazgas(double platuma, double ilguma)
    {
        KelioMazgas artimiausias = null;
        double maziausias = double.MaxValue;
        foreach (KelioMazgas mazgas in mazgai)
        {
            double atstumas = AtstumasKm(platuma, ilguma, mazgas.Platuma, mazgas.Ilguma);
            if (atstumas < maziausias)
            {
                maziausias = atstumas;
                artimiausias = mazgas;
            }
        }
        return artimiausias;
    }

    // Atstumas kilometrais tiesia linija tarp dviejų taškų.
    // Mažame plote (vieno miesto) Žemės paviršių galima laikyti plokščiu:
    //   1 platumos laipsnis ≈ 111,32 km;
    //   1 ilgumos laipsnis ≈ 111,32 km × cos(platumos) (Kaune ≈ 64 km).
    // Tada atstumas apskaičiuojamas pagal Pitagoro teoremą.
    private double AtstumasKm(double platuma1, double ilguma1, double platuma2, double ilguma2)
    {
        double kmPlatumos = (platuma2 - platuma1) * 111.32;
        double kmIlgumos = (ilguma2 - ilguma1) * 111.32 * Math.Cos(platuma1 * Math.PI / 180);
        return Math.Sqrt(kmPlatumos * kmPlatumos + kmIlgumos * kmIlgumos);
    }
}

// Techninė klasė vienam rezultatų lango įrašui: sporto vieta, maršrutas iki jos ir maršruto atkarpos.
// PradziosMazgas ir VietosMazgas reikalingi tik žemėlapiui: jungtims nuo pradžios taško
// iki kelio ir nuo kelio iki sporto vietos nupiešti.
public class MarsrutoRezultatas
{
    public SportoVieta Vieta { get; set; }
    public Marsrutas Marsrutas { get; set; }
    public List<KelioAtkarpa> KelioAtkarpos { get; set; }
    public KelioMazgas PradziosMazgas { get; set; }
    public KelioMazgas VietosMazgas { get; set; }
}
