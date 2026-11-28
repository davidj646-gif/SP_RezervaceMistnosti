using DataEntity;
using Microsoft.EntityFrameworkCore;

using var db = new RezervaceDbContext();
db.Database.Migrate();
db.SeedIfEmpty();
