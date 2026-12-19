using CineManager.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Reflection.Emit;
namespace CineManager.Data;
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }
    public DbSet<Film> Films => Set<Film>();
    public DbSet<Salle> Salles => Set<Salle>();
    public DbSet<Siege> Sieges => Set<Siege>();
    public DbSet<Tarif> Tarifs => Set<Tarif>();
    public DbSet<Seance> Seances => Set<Seance>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<ReservationSiege> ReservationSieges => Set<ReservationSiege>();
    public DbSet<Billet> Billets => Set<Billet>();
    public DbSet<SiegeVerrou> SiegesVerrous => Set<SiegeVerrou>();
    public DbSet<CarteFidelite> CartesFidelite => Set<CarteFidelite>();
    public DbSet<CodePromo> CodesPromo => Set<CodePromo>();
    public DbSet<BonCadeau> BonsCadeaux => Set<BonCadeau>();
    public DbSet<HappyHour> HappyHours => Set<HappyHour>();
    public DbSet<Favori> Favoris => Set<Favori>();
    public DbSet<LogAction> Logs => Set<LogAction>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Billet>()
       .HasIndex(b => b.Reference)
        .IsUnique();

        base.OnModelCreating(b); 
        b.Entity<Seance>().HasOne(s => s.Film).WithMany(f => f.Seances)
        .HasForeignKey(s => s.FilmId).OnDelete(DeleteBehavior.Restrict);
     
        b.Entity<Seance>().HasOne(s => s.Salle).WithMany(s => s.Seances)
           .HasForeignKey(s => s.SalleId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Siege>().HasOne(s => s.Salle).WithMany(s => s.Sieges)
        .HasForeignKey(s => s.SalleId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Reservation>().HasOne(r => r.User).WithMany(u => u.Reservations)
        .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Reservation>().HasOne(r => r.Seance).WithMany()
        .HasForeignKey(r => r.SeanceId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ReservationSiege>().HasOne(rs => rs.Reservation).WithMany(r => r.Sieges)
        .HasForeignKey(rs => rs.ReservationId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<ReservationSiege>().HasOne(rs => rs.Seance).WithMany(s => s.SiegesReserves)
        .HasForeignKey(rs => rs.SeanceId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ReservationSiege>().HasOne(rs => rs.Siege).WithMany()
        .HasForeignKey(rs => rs.SiegeId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<SiegeVerrou>().HasOne(v => v.Seance).WithMany()
        .HasForeignKey(v => v.SeanceId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<SiegeVerrou>().HasOne(v => v.Siege).WithMany()
        .HasForeignKey(v => v.SiegeId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Billet>().HasOne(x => x.Reservation).WithOne(r => r.Billet)
        .HasForeignKey<Billet>(x => x.ReservationId);
        b.Entity<CarteFidelite>().HasOne(c => c.User).WithOne(u => u.CarteFidelite)
        .HasForeignKey<CarteFidelite>(c => c.UserId);
        // ---- Index uniques = règles d'intégrité au niveau BD
        b.Entity<ReservationSiege>().HasIndex(x => new { x.SeanceId, x.SiegeId }).IsUnique();
        b.Entity<SiegeVerrou>().HasIndex(x => new { x.SeanceId, x.SiegeId }).IsUnique(); // BNF02
        b.Entity<Billet>().HasIndex(x => x.Reference).IsUnique();
        b.Entity<CodePromo>().HasIndex(x => x.Code).IsUnique();
        b.Entity<BonCadeau>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Favori>().HasIndex(x => new { x.UserId, x.FilmId }).IsUnique();
        b.Entity<Tarif>().HasIndex(x => new { x.TypeSalle, x.TypeSeance }).IsUnique();
        b.Entity<Seance>().HasIndex(x => new { x.SalleId, x.DateHeureDebut });
        // ---- Précision des montants + enums lisibles en BD
        b.Entity<Tarif>().Property(x => x.Prix).HasPrecision(10, 2);
        b.Entity<Reservation>().Property(x => x.MontantTotal).HasPrecision(10, 2);
        b.Entity<Reservation>().Property(x => x.MontantRemise).HasPrecision(10, 2);
        b.Entity<ReservationSiege>().Property(x => x.Prix).HasPrecision(10, 2);
        b.Entity<CodePromo>().Property(x => x.PourcentageRemise).HasPrecision(5, 2);
        b.Entity<BonCadeau>().Property(x => x.Montant).HasPrecision(10, 2);
        b.Entity<HappyHour>().Property(x => x.PourcentageRemise).HasPrecision(5, 2);
        b.Entity<Salle>().Property(x => x.Type).HasConversion<string>();
        b.Entity<Tarif>().Property(x => x.TypeSalle).HasConversion<string>();
        b.Entity<Tarif>().Property(x => x.TypeSeance).HasConversion<string>();
        b.Entity<Seance>().Property(x => x.Type).HasConversion<string>();
    }
}