using CineManager.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CineManager.Data;

public static class DbSeeder
{
    public static readonly string[] Roles = { "Administrateur", "Caissier", "Client" };

    public static async Task SeedAsync(IServiceProvider sp, IConfiguration cfg)
    {
        var db = sp.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        // 1) Rôles
        var roleMgr = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var r in Roles)
        {
            if (!await roleMgr.RoleExistsAsync(r))
            {
                await roleMgr.CreateAsync(new IdentityRole(r));
            }
        }

        // 2) Compte admin par défaut (mot de passe lu dans la config, jamais dans le code)
        var userMgr = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var email = cfg["Admin:Email"];
        var pwd = cfg["Admin:Password"];
        if (!string.IsNullOrEmpty(email) && !string.IsNullOrEmpty(pwd)
            && await userMgr.FindByEmailAsync(email) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                NomComplet = "Administrateur"
            };
            var res = await userMgr.CreateAsync(admin, pwd);
            if (res.Succeeded)
            {
                await userMgr.AddToRoleAsync(admin, "Administrateur");
            }
        }

        // 3) Tarifs
        if (!await db.Tarifs.AnyAsync())
        {
            db.Tarifs.AddRange(
                new Tarif { TypeSalle = TypeSalle.Salle2D, TypeSeance = TypeSeance.Normale, Prix = 50 },
                new Tarif { TypeSalle = TypeSalle.Salle3D, TypeSeance = TypeSeance.Normale, Prix = 70 },
                new Tarif { TypeSalle = TypeSalle.VIP, TypeSeance = TypeSeance.Normale, Prix = 100 },
                new Tarif { TypeSalle = TypeSalle.Salle2D, TypeSeance = TypeSeance.Evenement, Prix = 60 },
                new Tarif { TypeSalle = TypeSalle.Salle3D, TypeSeance = TypeSeance.Evenement, Prix = 80 },
                new Tarif { TypeSalle = TypeSalle.VIP, TypeSeance = TypeSeance.Evenement, Prix = 120 }
            );
            await db.SaveChangesAsync();
        }

        // 4) Salles + sièges
        if (!await db.Salles.AnyAsync())
        {
            var salles = new[]
            {
                new Salle { Nom = "Salle 1", Type = TypeSalle.Salle2D, NombreRangees = 8, SiegesParRangee = 12 },
                new Salle { Nom = "Salle 2", Type = TypeSalle.Salle3D, NombreRangees = 6, SiegesParRangee = 10 },
                new Salle { Nom = "Salle VIP", Type = TypeSalle.VIP, NombreRangees = 4, SiegesParRangee = 6 },
            };

            foreach (var s in salles)
            {
                s.Sieges = GenererSieges(s);
            }

            db.Salles.AddRange(salles);
            await db.SaveChangesAsync();
        }

        // 5) Films
        if (!await db.Films.AnyAsync())
        {
            db.Films.AddRange(
                new Film
                {
                    Titre = "Mission Impossible",
                    Genre = "Action",
                    DureeMinutes = 150,
                    Realisateur = "C. McQuarrie",
                    ClassificationAge = "-12"
                },
                new Film
                {
                    Titre = "Le Roi Lion",
                    Genre = "Animation",
                    DureeMinutes = 118,
                    Realisateur = "J. Favreau",
                    ClassificationAge = "Tout public"
                },
                new Film
                {
                    Titre = "Interstellar",
                    Genre = "Science-fiction",
                    DureeMinutes = 169,
                    Realisateur = "C. Nolan",
                    ClassificationAge = "-12"
                }
            );
            await db.SaveChangesAsync();
        }
    }

    private static List<Siege> GenererSieges(Salle salle)
    {
        var sieges = new List<Siege>();
        for (int r = 0; r < salle.NombreRangees; r++)
        {
            char lettreRangee = (char)('A' + r);
            for (int n = 1; n <= salle.SiegesParRangee; n++)
            {
                sieges.Add(new Siege
                {
                    Rangee = lettreRangee.ToString(),
                    Numero = n,
                    Salle = salle
                });
            }
        }
        return sieges;
    }
}