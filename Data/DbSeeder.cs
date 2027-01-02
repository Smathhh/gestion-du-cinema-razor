using CineManager.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace CineManager.Data;

public static class DbSeeder
{
    public static readonly string[] Roles = { "Administrateur", "Caissier", "Client" };

    public static async Task SeedAsync(IServiceProvider sp, IConfiguration cfg)
    {
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var logger = sp.GetService<ILoggerFactory>()?.CreateLogger("DbSeeder");

        if (db.Database.IsNpgsql())
        {
            var tablesExist = false;
            try
            {
                await db.Database.ExecuteSqlRawAsync("SELECT 1 FROM \"Films\" LIMIT 1");
                tablesExist = true;
            }
            catch
            {
                tablesExist = false;
            }

            if (!tablesExist)
            {
                var creator = db.Database.GetService<IRelationalDatabaseCreator>();
                try
                {
                    await creator.CreateTablesAsync();
                }
                catch (Npgsql.PostgresException ex) when (ex.SqlState == "42P07")
                {
                    // Tables already created concurrently by another serverless instance
                }
            }
        }
        else
        {
            await db.Database.MigrateAsync();
        }

        // 1) Rôles
        var roleMgr = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var r in Roles)
        {
            if (!await roleMgr.RoleExistsAsync(r))
            {
                await roleMgr.CreateAsync(new IdentityRole(r));
            }
        }

        // 2) Comptes de démonstration lus depuis user-secrets / variables d'environnement (BNF09)
        var userMgr = sp.GetRequiredService<UserManager<ApplicationUser>>();
        await EnsureSeedUserAsync(userMgr, logger, cfg["Admin:Email"], cfg["Admin:Password"], "Administrateur", "Administrateur");
        await EnsureSeedUserAsync(userMgr, logger, cfg["Caissier:Email"], cfg["Caissier:Password"], "Caissier Cinéma", "Caissier");
        var demoClient = await EnsureSeedUserAsync(userMgr, logger, cfg["Client:Email"], cfg["Client:Password"], "Yasmine El Amrani", "Client");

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
        var sallesDefinies = new[]
        {
            ("Salle 1", TypeSalle.Salle2D, 8, 12),
            ("Salle 2", TypeSalle.Salle3D, 6, 10),
            ("Salle VIP", TypeSalle.VIP, 4, 6),
            ("Salle 4 IMAX", TypeSalle.Salle3D, 8, 12)
        };
        foreach (var (nom, type, rows, cols) in sallesDefinies)
        {
            if (!await db.Salles.AnyAsync(s => s.Nom == nom))
            {
                var salle = new Salle { Nom = nom, Type = type, NombreRangees = rows, SiegesParRangee = cols };
                salle.Sieges = GenererSieges(salle);
                db.Salles.Add(salle);
            }
        }
        await db.SaveChangesAsync();

        // 5) Catalogue de 12 films existants avec affiches & synopsis (upsert)
        var catalogue = new[]
        {
            new Film
            {
                Titre = "Interstellar", Genre = "Science-fiction", DureeMinutes = 169, Realisateur = "C. Nolan",
                ClassificationAge = "-12", AfficheUrl = "https://image.tmdb.org/t/p/w500/gEU2QniE6E77NI6lCU6MxlNBvIx.jpg", EstALAffiche = true,
                Synopsis = "Alors que la Terre devient invivable, un groupe d'explorateurs traverse un trou de ver près de Saturne afin d'offrir un nouvel avenir à l'humanité."
            },
            new Film
            {
                Titre = "Dune : Deuxième Partie", Genre = "Science-fiction", DureeMinutes = 166, Realisateur = "D. Villeneuve",
                ClassificationAge = "-12", AfficheUrl = "https://image.tmdb.org/t/p/w500/1pdfLvkbY9ohJlCjQH2CZjjYVvJ.jpg", EstALAffiche = true,
                Synopsis = "Paul Atréides s'unit aux Fremen dans le désert d'Arrakis pour mener une révolte décisive et affronter son destin prophétique."
            },
            new Film
            {
                Titre = "Oppenheimer", Genre = "Drame", DureeMinutes = 180, Realisateur = "C. Nolan",
                ClassificationAge = "-12", AfficheUrl = "https://image.tmdb.org/t/p/w500/8Gxv8gSFCU0XGDykEGv7zR1n2ua.jpg", EstALAffiche = true,
                Synopsis = "Le portrait captivant du physicien J. Robert Oppenheimer et du projet Manhattan qui a changé à jamais le cours de l'histoire moderne."
            },
            new Film
            {
                Titre = "Mission Impossible", Genre = "Action", DureeMinutes = 150, Realisateur = "C. McQuarrie",
                ClassificationAge = "-12", AfficheUrl = "https://image.tmdb.org/t/p/w500/NNxYkU70HPurnNCSiCjYAmacwm.jpg", EstALAffiche = true,
                Synopsis = "Ethan Hunt et son équipe de l'IMF s'engagent dans une course contre la montre planétaire pour neutraliser une menace technologique mondiale."
            },
            new Film
            {
                Titre = "Spider-Man : Across the Spider-Verse", Genre = "Animation", DureeMinutes = 140, Realisateur = "J. Dos Santos",
                ClassificationAge = "Tout public", AfficheUrl = "https://image.tmdb.org/t/p/w500/8Vt6mWEReuy4Of61Lnj5Xj704m8.jpg", EstALAffiche = true,
                Synopsis = "Miles Morales est catapulté à travers le multivers, où il rencontre une équipe de Spider-Héros chargée de protéger l'existence même de chaque dimension."
            },
            new Film
            {
                Titre = "Le Roi Lion", Genre = "Animation", DureeMinutes = 118, Realisateur = "J. Favreau",
                ClassificationAge = "Tout public", AfficheUrl = "https://image.tmdb.org/t/p/w500/2bXbqYdUdNVa8VIWXVfclP2ICtT.jpg", EstALAffiche = true,
                Synopsis = "Dans la savane africaine, le jeune lionceau Simba doit trouver sa place dans le cycle de la vie et reconquérir le royaume qui lui revient de droit."
            },
            new Film
            {
                Titre = "The Batman", Genre = "Action", DureeMinutes = 176, Realisateur = "M. Reeves",
                ClassificationAge = "-12", AfficheUrl = "https://image.tmdb.org/t/p/w500/74xTEgt7R36Fpooo50r9T25onhq.jpg", EstALAffiche = true,
                Synopsis = "Dans les rues sombres de Gotham City, un jeune Bruce Wayne mène l'enquête sur une série de crimes mystérieux qui dévoilent la corruption de la ville."
            },
            new Film
            {
                Titre = "Inception", Genre = "Science-fiction", DureeMinutes = 148, Realisateur = "C. Nolan",
                ClassificationAge = "-12", AfficheUrl = "https://image.tmdb.org/t/p/w500/oYuLEt3zVCKq57qu2F8dT7NIa6f.jpg", EstALAffiche = true,
                Synopsis = "Dom Cobb est un voleur expérimenté capable de s'infiltrer dans les rêves pour dérober des secrets. On lui confie cette fois la mission inverse : implanter une idée."
            },
            new Film
            {
                Titre = "Gladiator II", Genre = "Action", DureeMinutes = 148, Realisateur = "R. Scott",
                ClassificationAge = "-16", AfficheUrl = "https://image.tmdb.org/t/p/w500/2cxhvwyEwRlysAmRH4iodkvo0z5.jpg", EstALAffiche = true,
                Synopsis = "Des années après le sacrifice de Maximus, Lucius est contraint d'entrer dans le Colisée pour défier les empereurs tyranniques de Rome."
            },
            new Film
            {
                Titre = "Vice-Versa 2", Genre = "Animation", DureeMinutes = 96, Realisateur = "K. Mann",
                ClassificationAge = "Tout public", AfficheUrl = "https://image.tmdb.org/t/p/w500/vpnVM9B6NMmQpWeZvzLvDESb2QY.jpg", EstALAffiche = true,
                Synopsis = "Riley entre dans l'adolescence et son quartier général cérébral accueille de nouvelles émotions inattendues, menées par Anxiété."
            },
            new Film
            {
                Titre = "Le Comte de Monte-Cristo", Genre = "Aventure", DureeMinutes = 178, Realisateur = "M. Delaporte",
                ClassificationAge = "Tout public", AfficheUrl = "https://image.tmdb.org/t/p/w500/bxT8jFcWNuWK5LmVo1oGhAm4dnZ.jpg", EstALAffiche = true,
                Synopsis = "Victime d'un complot, Edmond Dantès s'évade après quatorze ans de prison et revient sous l'identité du mystérieux Comte de Monte-Cristo."
            },
            new Film
            {
                Titre = "Les Évadés", Genre = "Drame", DureeMinutes = 142, Realisateur = "F. Darabont",
                ClassificationAge = "-12", AfficheUrl = "https://image.tmdb.org/t/p/w500/9cqNxx0GxF0bflZmeSMuL5tnGzr.jpg", EstALAffiche = true,
                Synopsis = "Condamné à tort, un banquier discret noue une amitié indéfectible derrière les murs de la prison de Shawshank et garde l'espoir de retrouver sa liberté."
            }
        };

        foreach (var item in catalogue)
        {
            var existing = await db.Films.FirstOrDefaultAsync(f => f.Titre == item.Titre);
            if (existing is null)
            {
                db.Films.Add(item);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(existing.AfficheUrl) || existing.AfficheUrl.StartsWith("/images/posters/", StringComparison.OrdinalIgnoreCase))
                    existing.AfficheUrl = item.AfficheUrl;
                if (string.IsNullOrWhiteSpace(existing.Synopsis))
                    existing.Synopsis = item.Synopsis;
                existing.EstALAffiche = true;
            }
        }
        await db.SaveChangesAsync();

        // 6) Programmation : garantir au moins 2 séances à venir pour CHAQUE film à l'affiche
        var filmsAffiche = await db.Films.Where(f => f.EstALAffiche).OrderBy(f => f.Id).ToListAsync();
        var sallesToutes = await db.Salles.OrderBy(s => s.Id).ToListAsync();

        if (filmsAffiche.Count > 0 && sallesToutes.Count > 0)
        {
            var now = DateTime.Now;
            var creneaux = new[] { 14, 17, 20, 22, 11 };
            var seancesExistantes = await db.Seances
                .Where(s => !s.EstAnnulee && s.DateHeureFin >= now)
                .ToListAsync();

            var nouvelles = new List<Seance>();
            int filmIdx = 0;
            foreach (var film in filmsAffiche)
            {
                var existCount = seancesExistantes.Count(s => s.FilmId == film.Id && s.DateHeureDebut >= now);
                var toAdd = Math.Max(0, 3 - existCount);
                if (toAdd == 0) { filmIdx++; continue; }

                int added = 0;
                for (int jour = 0; jour < 14 && added < toAdd; jour++)
                {
                    var dateBase = DateTime.Today.AddDays(jour);
                    for (int c = 0; c < creneaux.Length && added < toAdd; c++)
                    {
                        var debut = dateBase.AddHours(creneaux[(c + filmIdx) % creneaux.Length]);
                        if (debut <= now.AddMinutes(15)) continue;
                        var fin = debut.AddMinutes(film.DureeMinutes + 20);

                        for (int sIdx = 0; sIdx < sallesToutes.Count; sIdx++)
                        {
                            var salle = sallesToutes[(sIdx + filmIdx + jour) % sallesToutes.Count];
                            var conflit = seancesExistantes.Any(s =>
                                s.SalleId == salle.Id && debut < s.DateHeureFin && fin > s.DateHeureDebut);
                            if (conflit) continue;

                            var nouvelle = new Seance
                            {
                                FilmId = film.Id,
                                SalleId = salle.Id,
                                DateHeureDebut = debut,
                                DateHeureFin = fin,
                                Type = (added == 2 && filmIdx % 3 == 0) ? TypeSeance.Evenement : TypeSeance.Normale,
                                EstAnnulee = false
                            };
                            seancesExistantes.Add(nouvelle);
                            nouvelles.Add(nouvelle);
                            added++;
                            break;
                        }
                    }
                }
                filmIdx++;
            }

            if (nouvelles.Count > 0)
            {
                db.Seances.AddRange(nouvelles);
                await db.SaveChangesAsync();
            }
        }

        // 7) Codes promo par défaut
        if (!await db.CodesPromo.AnyAsync())
        {
            db.CodesPromo.AddRange(
                new CodePromo
                {
                    Code = "EMSI10", PourcentageRemise = 10,
                    DateExpiration = DateTime.UtcNow.AddMonths(12), UtilisationsMax = 500, EstActif = true
                },
                new CodePromo
                {
                    Code = "CINE20", PourcentageRemise = 20,
                    DateExpiration = DateTime.UtcNow.AddMonths(6), UtilisationsMax = 200, EstActif = true
                }
            );
            await db.SaveChangesAsync();
        }

        // 8) Créneau Happy Hour (14h–17h, -15%)
        if (!await db.HappyHours.AnyAsync())
        {
            db.HappyHours.Add(new HappyHour
            {
                HeureDebut = new TimeSpan(14, 0, 0),
                HeureFin = new TimeSpan(17, 0, 0),
                PourcentageRemise = 15,
                EstActif = true
            });
            await db.SaveChangesAsync();
        }

        // 9) Données fidélité / favoris / bon cadeau pour le client de démonstration
        if (demoClient is not null)
        {
            if (!await db.CartesFidelite.AnyAsync(c => c.UserId == demoClient.Id))
            {
                db.CartesFidelite.Add(new CarteFidelite
                {
                    UserId = demoClient.Id, Points = 120, Niveau = NiveauFidelite.Argent,
                    DateCreation = DateTime.UtcNow.AddMonths(-2), DateDernierGain = DateTime.UtcNow
                });
            }

            if (!await db.Favoris.AnyAsync(f => f.UserId == demoClient.Id))
            {
                var topIds = await db.Films.OrderBy(f => f.Id).Take(2).Select(f => f.Id).ToListAsync();
                foreach (var fid in topIds)
                    db.Favoris.Add(new Favori { UserId = demoClient.Id, FilmId = fid });
            }

            if (!await db.BonsCadeaux.AnyAsync(b => b.Code == "GC-DEMO50"))
            {
                db.BonsCadeaux.Add(new BonCadeau
                {
                    Code = "GC-DEMO50", Montant = 50m, EstUtilise = false,
                    AcheteurId = demoClient.Id, DateExpiration = DateTime.UtcNow.AddMonths(12)
                });
            }

            await db.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser?> EnsureSeedUserAsync(
        UserManager<ApplicationUser> userMgr,
        ILogger? logger,
        string? email,
        string? password,
        string nomComplet,
        string role)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger?.LogWarning("Configuration manquante pour le compte {Role} ({Role}:Email / {Role}:Password).", role, role, role);
            return null;
        }

        var existing = await userMgr.FindByEmailAsync(email);
        if (existing is null)
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                NomComplet = nomComplet
            };
            var res = await userMgr.CreateAsync(user, password);
            if (res.Succeeded)
            {
                await userMgr.AddToRoleAsync(user, role);
                logger?.LogInformation("Compte {Role} initialisé : {Email}", role, email);
                return user;
            }

            logger?.LogWarning("Impossible de créer le compte {Role} : {Errors}",
                role, string.Join(" | ", res.Errors.Select(e => e.Description)));
            return null;
        }

        if (!await userMgr.IsInRoleAsync(existing, role))
            await userMgr.AddToRoleAsync(existing, role);

        return existing;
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
                    EstVIP = salle.Type == TypeSalle.VIP,
                    Salle = salle
                });
            }
        }
        return sieges;
    }
}
