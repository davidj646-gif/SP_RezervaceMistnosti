using DataEntity.Data;
using DataEntity.Data.Base;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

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
        

        public void EnsureCreatedAndSeed()
        {
            Database.EnsureCreated();
            SeedIfEmpty();
        }

        public void SeedIfEmpty()
        {
            if (!Zamestnanci.Any())
            {
                var initial = new List<Zamestnanci>
                {
                    new Zamestnanci { Jmeno ="Jan",  Prijmeni="Novák",    Email="jan.novak@example.com" },
                    new Zamestnanci { Jmeno="Petr",  Prijmeni="Svoboda",  Email="petr.svoboda@example.com" },
                    new Zamestnanci { Jmeno="Karel", Prijmeni="Černý",    Email="karel.cerny@example.com" },
                    new Zamestnanci { Jmeno="Lucie", Prijmeni="Malá",     Email="lucie.mala@example.com" },
                    new Zamestnanci { Jmeno="Eva",   Prijmeni="Bílá",     Email="eva.bila@example.com" },
                    new Zamestnanci { Jmeno="Adam",  Prijmeni="Zelený",   Email="adam.zeleny@example.com" },
                    new Zamestnanci { Jmeno="Tomáš", Prijmeni="Dvořák",   Email="tomas.dvorak@example.com" },
                    new Zamestnanci { Jmeno="Marie", Prijmeni="Veselá",   Email="marie.vesela@example.com" },
                    new Zamestnanci { Jmeno="Jana",  Prijmeni="Horáková", Email="jana.horakova@example.com" },
                    new Zamestnanci { Jmeno="Filip", Prijmeni="Král",     Email="filip.kral@example.com" }
                };
                Zamestnanci.AddRange(initial);
                SaveChanges();
            }
        }
    }
}
