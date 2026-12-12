namespace ViskasSportui.Models;

// Treniruotės sudarymo formos duomenys (ne DB esybė)
public class TreniruotesFormosModelis
{
    public int? ProgramaId { get; set; }
    public string? Tikslas { get; set; }
    public int? TrukmeMinutemis { get; set; }
    public string? Intensyvumas { get; set; }
}

public record PlanoPunktas(string Pavadinimas, int Minutes);

// Sudarytas treniruotės planas (rodomas Treniruotės plano lange; į DB patenka tik naudotojui paspaudus „Išsaugoti“)
public class TreniruotesPlanoModelis
{
    public TreniruotesFormosModelis Forma { get; set; } = new();
    public string ProgramosPavadinimas { get; set; } = "";
    public string ApkrovosLygis { get; set; } = "";
    public List<PlanoPunktas> Punktai { get; set; } = new();
    public bool Issaugota { get; set; }
}
