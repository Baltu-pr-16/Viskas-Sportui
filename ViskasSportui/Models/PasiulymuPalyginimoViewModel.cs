namespace ViskasSportui.Models;

// Pasiūlymų surinkimo ir palyginimo lango duomenys
public class PasiulymuPalyginimoViewModel
{
    public SportoPreke Preke { get; set; }
    public PasiulymuPaieskosUzklausosViewModel Kriterijai { get; set; }
    public List<PrekesPasiulymas> Pasiulymai { get; set; } = new();
}

// Vienas pasiūlymas, gautas iš internetinės parduotuvės sistemos (dar neįrašytas į DB)
public class PasiulymoRezultatas
{
    public string Parduotuve { get; set; }
    public decimal Kaina { get; set; }
    public string Nuoroda { get; set; }
    public DateTime SurinkimoData { get; set; }
    public bool? Prieinama { get; set; }
}
