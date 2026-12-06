using System;

namespace CineManager.Models.Entities;
public class Reservation
{
    public int Id { get; set; }
    public string? UserId { get; set; } // null si vente au guichet sans compte
    public ApplicationUser? User { get; set; }
    public int SeanceId { get; set; }
    public Seance Seance { get; set; } = null!;
    public DateTime DateReservation { get; set; } = DateTime.UtcNow;
    public decimal MontantTotal { get; set; }
    public decimal MontantRemise { get; set; }
    public StatutReservation Statut { get; set; } = StatutReservation.Payee;
    public bool VenteGuichet { get; set; }
    public string? CaissierId { get; set; }
    public Billet? Billet { get; set; }
    public ICollection<ReservationSiege> Sieges { get; set; } = new List<ReservationSiege>();
}
public class ReservationSiege
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public int SeanceId { get; set; }
    public Seance Seance { get; set; } = null!;
    public int SiegeId { get; set; }
    public Siege Siege { get; set; } = null!;
    public decimal Prix { get; set; }
}
public class Billet
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public string Reference { get; set; } = string.Empty; // unique
    public bool EstUtilise { get; set; }
    public DateTime? DateValidation { get; set; }
}
// Verrouillage temporaire 10 min (BNF02)
public class SiegeVerrou
{
    public int Id { get; set; }
    public int SeanceId { get; set; }
    public Seance Seance { get; set; } = null!;
    public int SiegeId { get; set; }
    
public Siege Siege { get; set; } = null!;
    public string UserId { get; set; } = string.Empty;
    public DateTime ExpireLe { get; set; }
}