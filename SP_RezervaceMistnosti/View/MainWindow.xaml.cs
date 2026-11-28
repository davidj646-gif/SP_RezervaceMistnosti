using DataEntity;
using DataEntity.Data;
using Sklad;
using SP_RezervaceMistnosti.ViewModels;
using System.Data.Common;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SP_RezervaceMistnosti.View
{
    public partial class MainWindow : Window
    {
        private readonly MainWindowVM _vm = new();

        public MainWindow()
        {
            InitializeComponent();
            DataContext = _vm;
            Loaded += (_, _) => Nacist(true);
        }

        private void Nacist(bool nacistCiselniky)
        {
            var termin = Budouci.IsChecked == true ? FiltrTerminu.Budouci
                : Historie.IsChecked == true ? FiltrTerminu.Historie : FiltrTerminu.Vsechny;
            try
            {
                using var db = new RezervaceDbContext();
                _vm.Nacist(db, termin, nacistCiselniky);
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(this, "Přehled se nepodařilo načíst.", chyba);
            }
        }

        private void Obnovit_Click(object sender, RoutedEventArgs e) => Nacist(true);
        private void Vyhledat_Click(object sender, RoutedEventArgs e) => Nacist(false);
        private void Pridat_Click(object sender, RoutedEventArgs e) => OtevritRezervaci(null);

        private void Zmenit_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.VybranaRezervace is { } rezervace)
                OtevritRezervaci(rezervace.RezervaceId);
        }

        private void Prehled_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is DependencyObject prvek &&
                ItemsControl.ContainerFromElement(Prehled, prvek) is DataGridRow { Item: Rezervace rezervace })
                OtevritRezervaci(rezervace.RezervaceId);
        }

        private void OtevritRezervaci(int? id)
        {
            try
            {
                using var db = new RezervaceDbContext();
                var rezervace = id.HasValue ? db.Rezervace.Find(id.Value) : null;
                if (id.HasValue && rezervace is null)
                {
                    MessageBox.Show(this, "Vybraná rezervace už neexistuje.", "Záznam se změnil",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    Nacist(false);
                    return;
                }

                string nazev = id.HasValue ? "Změna rezervace" : "Přidání rezervace";
                var editor = new RezervaceEditView(db, rezervace, nazev);
                var dialog = VytvoritDialog(nazev, editor, 790, 645, 740, 470);
                if (dialog.ShowDialog() == true)
                    Nacist(false);
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(this, "Formulář rezervace se nepodařilo načíst.", chyba);
            }
        }

        private void Smazat_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.VybranaRezervace is not { } rezervace)
                return;

            if (rezervace.CasDo <= DateTime.Now)
            {
                MessageBox.Show(this, "Uskutečněnou rezervaci nelze smazat.", "Historie rezervací",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                Nacist(false);
                return;
            }

            var text = $"Smazat rezervaci místnosti {rezervace.Mistnost.NazevMistnosti} "
                + $"od {rezervace.CasOd:dd.MM.yyyy HH:mm}?";
            if (MessageBox.Show(this, text, "Smazat rezervaci", MessageBoxButton.YesNo,
                    MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
                return;

            using var db = new RezervaceDbContext();
            db.Rezervace.Remove(new Rezervace
            {
                RezervaceId = rezervace.RezervaceId,
                RowVersion = rezervace.RowVersion
            });
            Globals.UlozitData(db, this);
            Nacist(false);
        }

        private void Mistnosti_Click(object sender, RoutedEventArgs e) => OtevritCiselnik(true);
        private void Zamestnanci_Click(object sender, RoutedEventArgs e) => OtevritCiselnik(false);

        private void OtevritCiselnik(bool mistnosti)
        {
            try
            {
                using var db = new RezervaceDbContext();
                var ciselnik = new CiselnikView(db, mistnosti);
                var dialog = VytvoritDialog(ciselnik.Nazev, ciselnik, mistnosti ? 570 : 720, 500,
                    mistnosti ? 490 : 650, 380);
                dialog.Closing += ciselnik.PriZavirani;
                dialog.ShowDialog();
                Nacist(true);
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(this, "Číselník se nepodařilo načíst.", chyba);
            }
        }

        private Window VytvoritDialog(string nazev, UserControl obsah,
            double sirka, double vyska, double minimalniSirka, double minimalniVyska)
        {
            return new Window
            {
                Title = nazev,
                Content = obsah,
                Owner = this,
                Width = sirka,
                Height = vyska,
                MinWidth = minimalniSirka,
                MinHeight = minimalniVyska,
                Language = Language,
                FontFamily = FontFamily,
                FontSize = FontSize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ShowInTaskbar = false
            };
        }
    }
}
