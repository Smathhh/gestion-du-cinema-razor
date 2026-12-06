using Microsoft.AspNetCore.Identity;

namespace CineManager.Models.Entities;
public class ApplicationUser : IdentityUser
{
    public string NomComplet { get; set; } = string.Empty;
    public DateTime DateInscription { get; set; } = DateTime.UtcNow;
    public CarteFidelite? CarteFidelite { get; set; }
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<Favori> Favoris { get; set; } = new List<Favori>();
}