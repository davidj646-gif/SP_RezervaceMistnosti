using DataEntity;
using Microsoft.EntityFrameworkCore;
using Sklad;
using System.Windows;

namespace SP_RezervaceMistnosti
{
    public partial class App : Application
    {
        private RezervaceDbContext? _context;

        public App()
        {
            InitializeComponent();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            _context = new RezervaceDbContext();
            _context.Database.Migrate();
            _context.SeedIfEmpty();
            Globals.context = _context;

            base.OnStartup(e);

            MainWindow = new View.MainWindow();
            MainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _context?.Dispose();
            base.OnExit(e);
        }
    }
}
