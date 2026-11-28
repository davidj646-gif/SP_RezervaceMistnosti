using DataEntity;
using DataEntity.Data;
using Sklad;
using SP_RezervaceMistnosti.ViewModels;
using System.Data.Common;
using System.Windows;
using System.Windows.Controls;

namespace SP_RezervaceMistnosti.View
{
    public partial class RezervaceEditView : UserControl
    {
        private readonly RezervaceDbContext _db;
        private readonly RezervaceEditVM _vm;

        internal RezervaceEditView(RezervaceDbContext db, Rezervace? rezervace, string nazev)
        {
            _db = db;
            _vm = new RezervaceEditVM(db, rezervace);
            _vm.VyhledatMistnosti();
            InitializeComponent();
            DataContext = _vm;
            Titulek.Text = nazev;
        }

        private void Vyhledat_Click(object sender, RoutedEventArgs e)
        {
            ChybaFormulare.Text = string.Empty;
            try
            {
                _vm.VyhledatMistnosti();
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(Window.GetWindow(this), "Místnosti se nepodařilo vyhledat.", chyba);
            }
        }

        private void Ulozit_Click(object sender, RoutedEventArgs e)
        {
            var dialog = Window.GetWindow(this);
            ChybaFormulare.Text = string.Empty;
            try
            {
                var chyba = _vm.PripravitUlozeni();
                if (chyba is not null)
                {
                    ChybaFormulare.Text = chyba;
                    return;
                }

                if (Globals.UlozitData(_db, dialog))
                    dialog.DialogResult = true;
            }
            catch (DbException chyba)
            {
                Globals.ZobrazitChybuDatabaze(dialog, "Rezervaci se nepodařilo ověřit.", chyba);
            }
        }

        private void NeplatneDatum(object sender, DatePickerDateValidationErrorEventArgs e)
        {
            if (sender is DatePicker vyber)
                vyber.SelectedDate = null;
        }
    }
}
