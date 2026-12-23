namespace CineManager.DTOs // adapte au namespace de tes DTOs guichet
{
    public class RemplissageDto
    {
        public int SeanceId { get; set; }
        public string Seance { get; set; } = string.Empty; // ex. "18:30 - Film (Salle 1)"
        public int Vendus { get; set; }
        public int Capacite { get; set; }
        public double Pourcentage { get; set; }
    }
}
