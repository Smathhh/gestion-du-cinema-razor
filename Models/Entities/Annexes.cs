using CineManager.Models.Entities;
using System;

public class CarteFidelite
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public int Points { get; set; }
    public NiveauFidelite Niveau { get; set; } = NiveauFidelite.Bronze;
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
    public DateTime DateDernierGain { get; set; } = DateTime.UtcNow; // expiration 12 mois
}
public class CodePromo
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public decimal PourcentageRemise { get; set; }
    public DateTime DateExpiration { get; set; }
    public int UtilisationsMax { get; set; }
    public int Utilisations { get; set; }
    public bool EstActif { get; set; } = true;
}
public class BonCadeau
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public decimal Montant { get; set; }
    public bool EstUtilise { get; set; }
    public string? AcheteurId { get; set; }
    public DateTime DateExpiration { get; set; }
}
public class HappyHour
{
    public int Id { get; set; }
    public TimeSpan HeureDebut { get; set; }
    public TimeSpan HeureFin { get; set; }
    public decimal PourcentageRemise { get; set; }
    public bool EstActif { get; set; } = true;
}
public class Favori
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public int FilmId { get; set; }
    public Film Film { get; set; } = null!;
}
public class LogAction
{
public int Id { get; set; }
    public DateTime DateUtc { get; set; } = DateTime.UtcNow;
    public string? UserId { get; set; }
    public string? UserName { get; set; }
    public string Action { get; set; } = string.Empty; // "Connexion", "CreationSeance"...
    public string? Details { get; set; }
    public string? AdresseIp { get; set; }
}