using DataEntity;
using DataEntity.Data;
using DataEntity.Data.Base;
using Microsoft.EntityFrameworkCore;
using Sklad;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Data.Common;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;

namespace SP_RezervaceMistnosti.View
{
    public partial class CiselnikView : UserControl
    {
        private readonly RezervaceDbContext _db;

        internal CiselnikView(RezervaceDbContext db, bool mistnosti)
        {
            _db = db;
            InitializeComponent();

            Nazev = mistnosti ? "Zasedací místnosti" : "Zaměstnanci";
            Titulek.Text = Nazev;
            AutomationProperties.SetName(Tabulka, Nazev);

            if (mistnosti)
            {
                db.Mistnosti.OrderBy(m => m.MistnostiId).Load();
                Tabulka.Columns.Add(Sloupec("ID", nameof(Mistnosti.MistnostiId), new(52), pouzeCteni: true));
                Tabulka.Columns.Add(Sloupec("Název místnosti", nameof(Mistnosti.NazevMistnosti), new(1, DataGridLengthUnitType.Star)));
                Tabulka.Columns.Add(Sloupec("Kapacita", nameof(Mistnosti.Kapacita), new(105)));
                Tabulka.ItemsSource = db.Mistnosti.Local.ToObservableCollection();
            }
            else
            {
                db.Zamestnanci.OrderBy(z => z.ZamestnanciId).Load();
                Tabulka.Columns.Add(Sloupec("ID", nameof(Zamestnanci.ZamestnanciId), new(52), pouzeCteni: true));
                Tabulka.Columns.Add(Sloupec("Jméno", nameof(Zamestnanci.Jmeno), new(1, DataGridLengthUnitType.Star)));
                Tabulka.Columns.Add(Sloupec("Příjmení", nameof(Zamestnanci.Prijmeni), new(1.15, DataGridLengthUnitType.Star)));
                Tabulka.Columns.Add(Sloupec("E-mail", nameof(Zamestnanci.Email), new(1.65, DataGridLengthUnitType.Star)));
                Tabulka.ItemsSource = db.Zamestnanci.Local.ToObservableCollection();
            }

            Tabulka.SelectionChanged += (_, _) => AktualizovatNavigaci();
            ((INotifyCollectionChanged)Tabulka.Items).CollectionChanged += (_, _) => AktualizovatNavigaci();
            Tabulka.BeginningEdit += (_, _) => Vysledek.Text = string.Empty;
            Tabulka.SelectedItem = Tabulka.Items.OfType<BaseModel>().FirstOrDefault();
            AktualizovatNavigaci();
        }

        public string Nazev { get; }

        private DataGridTextColumn Sloupec(string titulek, string vlastnost, DataGridLength sirka, bool pouzeCteni = false)
        {
            var vazba = new Binding(vlastnost)
            {
                Mode = pouzeCteni ? BindingMode.OneWay : BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                ValidatesOnDataErrors = !pouzeCteni,
                ValidatesOnExceptions = !pouzeCteni
            };
            if (pouzeCteni)
                vazba.StringFormat = "{0:#}";

            return new DataGridTextColumn
            {
                Header = titulek,
                Binding = vazba,
                Width = sirka,
                IsReadOnly = pouzeCteni,
                EditingElementStyle = (Style)FindResource(typeof(TextBox))
            };
        }

        private List<BaseModel> Radky() => Tabulka.Items.OfType<BaseModel>().ToList();

        private int VybranyIndex(List<BaseModel> radky) =>
            Tabulka.SelectedItem is BaseModel zaznam ? radky.IndexOf(zaznam) : -1;

        private void AktualizovatNavigaci()
        {
            var radky = Radky();
            int index = VybranyIndex(radky);
            Pozice.Text = $"{index + 1} z {radky.Count}";
            Prvni.IsEnabled = radky.Count > 0 && index != 0;
            Predchozi.IsEnabled = index > 0;
            Dalsi.IsEnabled = index + 1 < radky.Count;
            Posledni.IsEnabled = radky.Count > 0 && index != radky.Count - 1;
            Smazat.IsEnabled = index >= 0;
        }

        private void Navigovat_Click(object sender, RoutedEventArgs e)
        {
            if (!DokoncitEditaci())
                return;

            var radky = Radky();
            int index = VybranyIndex(radky);
            int cil = ((Button)sender).Tag switch
            {
                "Prvni" => 0,
                "Predchozi" => index - 1,
                "Dalsi" => index + 1,
                _ => radky.Count - 1
            };

            if (cil >= 0 && cil < radky.Count)
            {
                Tabulka.SelectedItem = radky[cil];
                Tabulka.ScrollIntoView(radky[cil]);
            }
        }

        private bool DokoncitEditaci() =>
            Tabulka.CommitEdit(DataGridEditingUnit.Cell, true) && Tabulka.CommitEdit(DataGridEditingUnit.Row, true);

        private bool Ulozit(Window dialog)
        {
            if (!DokoncitEditaci())
            {
                MessageBox.Show(dialog, "Opravte neplatnou hodnotu v upravovaném řádku.", "Zkontrolujte údaje",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return Globals.UlozitData(_db, dialog);
        }

        private void Ulozit_Click(object sender, RoutedEventArgs e)
        {
            Vysledek.Text = Ulozit(Window.GetWindow(this)) ? "Změny uloženy." : string.Empty;
        }

        private void Smazat_Click(object sender, RoutedEventArgs e)
        {
            if (Tabulka.SelectedItem is not BaseModel zaznam)
                return;

            var dialog = Window.GetWindow(this);
            try
            {
                bool maRezervace = zaznam switch
                {
                    Mistnosti { MistnostiId: > 0 } mistnost => _db.Rezervace.Any(r => r.MistnostiId == mistnost.MistnostiId),
                    Zamestnanci { ZamestnanciId: > 0 } zamestnanec => _db.Rezervace.Any(r => r.ZamestnanciId == zamestnanec.ZamestnanciId),
                    _ => false
                };

                if (maRezervace)
                {
                    MessageBox.Show(dialog, "Tento záznam nelze smazat, protože k němu existuje rezervace.",
                        "Záznam se používá", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(dialog, "Záznam se nepodařilo ověřit.", chyba);
                return;
            }

            if (MessageBox.Show(dialog, $"Smazat záznam „{zaznam}“? Změna se projeví po uložení.",
                    "Smazat záznam", MessageBoxButton.YesNo, MessageBoxImage.Question,
                    MessageBoxResult.No) != MessageBoxResult.Yes)
                return;

            Tabulka.CancelEdit(DataGridEditingUnit.Cell);
            Tabulka.CancelEdit(DataGridEditingUnit.Row);
            if (_db.Entry(zaznam).State != EntityState.Detached)
                _db.Remove(zaznam);
            Vysledek.Text = "Smazání potvrďte tlačítkem Uložit.";
        }

        private void Zavrit_Click(object sender, RoutedEventArgs e) => Window.GetWindow(this).Close();

        internal void PriZavirani(object? sender, CancelEventArgs e)
        {
            if (DokoncitEditaci() && !_db.ChangeTracker.HasChanges())
                return;

            var dialog = (Window)sender!;
            var volba = MessageBox.Show(dialog, "Uložit změny v číselníku před zavřením?", "Neuložené změny",
                MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
            e.Cancel = volba == MessageBoxResult.Cancel || (volba == MessageBoxResult.Yes && !Ulozit(dialog));
        }
    }
}
