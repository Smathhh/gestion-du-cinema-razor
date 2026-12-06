using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace CineManager.Models.Entities;
public class Film
{
    public int Id { get; set; }
    [Required, StringLength(150)]
    public string Titre { get; set; } = string.Empty;
    [StringLength(2000)]
    public string? Synopsis { get; set; }
    [Range(30, 300, ErrorMessage = "Durée entre 30 et 300 minutes")]
    public int DureeMinutes { get; set; }
    [Required, StringLength(50)]
    public string Genre { get; set; } = string.Empty;
    [StringLength(100)]
    public string? Realisateur { get; set; }
    [StringLength(20)]
    public string ClassificationAge { get; set; } = "Tout public";
    public string? AfficheUrl { get; set; }
    public bool EstALAffiche { get; set; } = true;
    public ICollection<Seance> Seances { get; set; } = new List<Seance>();
}
public class Salle
{
    public int Id { get; set; }
    [Required, StringLength(50)]
    public string Nom { get; set; } = string.Empty;
    public TypeSalle Type { get; set; }
    [Range(1, 26)]
    public int NombreRangees { get; set; }
    [Range(1, 40)]
    public int SiegesParRangee { get; set; }
    [NotMapped]
    public int Capacite => NombreRangees * SiegesParRangee;
    public ICollection<Siege> Sieges { get; set; } = new List<Siege>();
    public ICollection<Seance> Seances { get; set; } = new List<Seance>();
}
public class Siege
{
    public int Id { get; set; }
    public int SalleId { get; set; }
    public Salle Salle { get; set; } = null!;
    [StringLength(2)]
    public string Rangee { get; set; } = "A"; // A, B, C...
    public int Numero { get; set; } // 1, 2, 3...
    public bool EstVIP { get; set; }
}
public class Tarif
{
    public int Id { get; set; }
    public TypeSalle TypeSalle { get; set; }
    public TypeSeance TypeSeance { get; set; }
    [Range(0, 1000)]
    public decimal Prix { get; set; } // en MAD
}
public class Seance
{
    public int Id { get; set; }
    public int FilmId { get; set; }
    public Film Film { get; set; } = null!;
    public int SalleId { get; set; }
    public Salle Salle { get; set; } = null!;
    public DateTime DateHeureDebut { get; set; }
    public DateTime DateHeureFin { get; set; } // calculée : début + durée + marge
    public TypeSeance Type { get; set; } = TypeSeance.Normale;
    public bool EstAnnulee { get; set; }
    public ICollection<ReservationSiege> SiegesReserves { get; set; } = new List<ReservationSiege>();
}