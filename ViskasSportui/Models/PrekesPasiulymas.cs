namespace ViskasSportui.Models
{
    public class PrekesPasiulymas
    {
        public int Id { get; set; }
        // Ryšys „priklauso Sporto prekei“ (DB stulpelis fk_sporto_preke)
        public int PrekeId { get; set; }
        public double Kaina { get; set; }
        public string Nuoroda { get; set; }
        public DateTime SurinkimoData { get; set; }
        public Boolean Prieinama { get; set; }
    }
}
