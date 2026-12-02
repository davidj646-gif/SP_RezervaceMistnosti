using DataEntity.Data;
using Microsoft.EntityFrameworkCore;

namespace DataEntity
{
    public class RezervaceDbContext : DbContext
    {
        public DbSet<Mistnosti> Mistnosti => Set<Mistnosti>();
        public DbSet<Zamestnanci> Zamestnanci => Set<Zamestnanci>();
        public DbSet<Rezervace> Rezervace => Set<Rezervace>();
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.
                    UseSqlServer(
                        "Data Source=(localdb)\\MSSQLLocalDB;" +
                        "Database=RezervaceMistnosti;" +
                        "Integrated Security=true;" +
                        "TrustServerCertificate=true")
                    .UseLazyLoadingProxies();
            }
        }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Mistnosti>()
                .ToTable(table => table.HasCheckConstraint(
                    "CK_Mistnosti_Kapacita",
                    "[Kapacita] > 0")); // [9] Kapacita zasedací místnosti musí být větší než 0

            modelBuilder.Entity<Rezervace>(rezervace =>
            {
                rezervace.Property(r => r.CasOd).HasColumnType("datetime2"); // [10, 11] Podpora časových intervalů rezervace
                rezervace.Property(r => r.CasDo).HasColumnType("datetime2"); // [10, 11] Podpora časových intervalů rezervace

                rezervace.HasOne(r => r.Mistnost)     // [4] Každá rezervace se vztahuje právě k jedné místnosti
                    .WithMany(m => m.Rezervace)      // [5, 6] Místnost může mít 0..N rezervací
                    .HasForeignKey(r => r.MistnostiId)
                    .OnDelete(DeleteBehavior.ClientNoAction); // [13] Nelze smazat místnost s existující rezervací

                rezervace.HasOne(r => r.Zamestnanec) // [1] Každá rezervace je vytvořena právě jedním zaměstnancem
                    .WithMany(z => z.Rezervace)      // [2, 3] Zaměstnanec může mít 0..N rezervací
                    .HasForeignKey(r => r.ZamestnanciId)
                    .OnDelete(DeleteBehavior.ClientNoAction); // [13] Nelze smazat zaměstnance s existující rezervací

                rezervace.ToTable(table =>
                {
                    // [7] Zákaz časového překryvu místnosti (implementace v SQL triggeru v migraci)
                    // [8] Zákaz překryvu více rezervací různých místností u jednoho zaměstnance (SQL trigger v migraci)
                    // [11] Zahájení nové rezervace v budoucnosti při vložení (INSERT v triggeru / aplikační logice)
                    table.HasTrigger("TR_Rezervace_Integrita");

                    table.UseSqlOutputClause(false);

                    // [10] Maximální délka jedné rezervace je 8 hodin (28 800 s)
                    // [11] Datum a čas ukončení musí být pozdější než datum a čas zahájení ([CasDo] > [CasOd])
                    table.HasCheckConstraint("CK_Rezervace_Interval", """
                        [CasDo] > [CasOd] AND (
                            DATEDIFF_BIG(SECOND, [CasOd], [CasDo]) < 28800 OR (
                                DATEDIFF_BIG(SECOND, [CasOd], [CasDo]) = 28800 AND
                                DATEPART(NANOSECOND, [CasDo]) <= DATEPART(NANOSECOND, [CasOd])
                            )
                        )
                        """);

                    // [12] Účel rezervace musí být povinně vyplněn (neprázdný text)
                    table.HasCheckConstraint("CK_Rezervace_Ucel", """
                        DATALENGTH(TRIM(
                            NCHAR(9) + NCHAR(10) + NCHAR(11) + NCHAR(12) + NCHAR(13) + NCHAR(32) +
                            NCHAR(133) + NCHAR(160) + NCHAR(5760) +
                            NCHAR(8192) + NCHAR(8193) + NCHAR(8194) + NCHAR(8195) + NCHAR(8196) +
                            NCHAR(8197) + NCHAR(8198) + NCHAR(8199) + NCHAR(8200) + NCHAR(8201) + NCHAR(8202) +
                            NCHAR(8232) + NCHAR(8233) + NCHAR(8239) + NCHAR(8287) + NCHAR(12288)
                            FROM [Ucel] COLLATE Latin1_General_100_BIN2
                        )) > 0
                        """);
                });
            });
        }

        public void EnsureCreatedAndSeed()
        {
            Database.Migrate();
            SeedIfEmpty();
        }

        public void SeedIfEmpty()
        {
            if (!Zamestnanci.Any())
            {
                var initial = new List<Zamestnanci>
                {
                    new Zamestnanci { Jmeno = "Jan",   Prijmeni = "Novák",    Email = "jan.novak@example.com" },
                    new Zamestnanci { Jmeno = "Petr",  Prijmeni = "Svoboda",  Email = "petr.svoboda@example.com" },
                    new Zamestnanci { Jmeno = "Karel", Prijmeni = "Černý",    Email = "karel.cerny@example.com" },
                    new Zamestnanci { Jmeno = "Lucie", Prijmeni = "Malá",     Email = "lucie.mala@example.com" },
                    new Zamestnanci { Jmeno = "Eva",   Prijmeni = "Bílá",     Email = "eva.bila@example.com" },
                    new Zamestnanci { Jmeno = "Adam",  Prijmeni = "Zelený",   Email = "adam.zeleny@example.com" },
                    new Zamestnanci { Jmeno = "Tomáš", Prijmeni = "Dvořák",   Email = "tomas.dvorak@example.com" },
                    new Zamestnanci { Jmeno = "Marie", Prijmeni = "Veselá",   Email = "marie.vesela@example.com" },
                    new Zamestnanci { Jmeno = "Jana",  Prijmeni = "Horáková", Email = "jana.horakova@example.com" },
                    new Zamestnanci { Jmeno = "Filip", Prijmeni = "Král",     Email = "filip.kral@example.com" }
                };
                Zamestnanci.AddRange(initial);
                SaveChanges();
            }
            if (!Mistnosti.Any())
            {
                var datum = DateTime.Now;

                Mistnosti.AddRange(
                    new Mistnosti { NazevMistnosti = "Zasedačka A", Kapacita = 12, Datum = datum },
                    new Mistnosti { NazevMistnosti = "Zasedačka B", Kapacita = 6, Datum = datum },
                    new Mistnosti { NazevMistnosti = "Zasedačka C", Kapacita = 8, Datum = datum },
                    new Mistnosti { NazevMistnosti = "Velká aula", Kapacita = 30, Datum = datum }
                );

                SaveChanges();
            }
        }
    }
}