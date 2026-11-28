using DataEntity.Data.Base;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;
using System.Windows;

namespace Sklad
{
    public static class Globals
    {
        public static bool UlozitData(DbContext context, Window owner)
        {
            var chyby = context.ChangeTracker.Entries<BaseModel>()
                .Where(e => e.State is EntityState.Added or EntityState.Modified)
                .SelectMany(e => e.Entity.ValidateAll())
                .Select(chyba => chyba.ErrorMessage)
                .Distinct()
                .ToList();

            if (chyby.Count > 0)
            {
                MessageBox.Show(owner, string.Join(Environment.NewLine, chyby), "Zkontrolujte údaje",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            try
            {
                context.SaveChanges();
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                MessageBox.Show(owner, "Záznam mezitím někdo změnil nebo smazal. Zavřete formulář a načtěte údaje znovu.",
                    "Záznam se změnil", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception chyba) when (chyba is DbUpdateException or DbException)
            {
                ZobrazitChybuDatabaze(owner, "Změny se nepodařilo uložit.", chyba);
            }

            return false;
        }

        public static void ZobrazitChybuDatabaze(Window? owner, string zprava, Exception chyba)
        {
            string text = zprava + Environment.NewLine + Environment.NewLine + chyba.GetBaseException().Message;
            if (owner is null)
                MessageBox.Show(text, "Chyba databáze", MessageBoxButton.OK, MessageBoxImage.Error);
            else
                MessageBox.Show(owner, text, "Chyba databáze", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
