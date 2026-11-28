using DataEntity;
using DataEntity.Data;
using Microsoft.EntityFrameworkCore;

namespace SP_RezervaceMistnosti.ViewModels
{
    internal enum FiltrTerminu { Vsechny, Budouci, Historie }

    internal sealed record PolozkaFiltru(int? Id, string Nazev);

    internal sealed class MainWindowVM : BaseVM
    {
        private IReadOnlyList<PolozkaFiltru> _mistnosti = [];
        private IReadOnlyList<PolozkaFiltru> _zamestnanci = [];
        private IReadOnlyList<Rezervace> _rezervace = [];
        private PolozkaFiltru? _filtrMistnosti;
        private PolozkaFiltru? _filtrZamestnance;
        private Rezervace? _vybranaRezervace;

        public IReadOnlyList<PolozkaFiltru> Mistnosti => _mistnosti;
        public IReadOnlyList<PolozkaFiltru> Zamestnanci => _zamestnanci;
        public IReadOnlyList<Rezervace> Rezervace => _rezervace;
        public bool PrazdnyPrehled => Rezervace.Count == 0;
        public bool MuzeZmenit => VybranaRezervace is not null;
        public bool MuzeSmazat => VybranaRezervace?.CasDo > DateTime.Now;

        public PolozkaFiltru? FiltrMistnosti
        {
            get => _filtrMistnosti;
            set => SetProperty(ref _filtrMistnosti, value);
        }

        public PolozkaFiltru? FiltrZamestnance
        {
            get => _filtrZamestnance;
            set => SetProperty(ref _filtrZamestnance, value);
        }

        public Rezervace? VybranaRezervace
        {
            get => _vybranaRezervace;
            set
            {
                if (SetProperty(ref _vybranaRezervace, value))
                {
                    OnPropertyChanged(nameof(MuzeZmenit));
                    OnPropertyChanged(nameof(MuzeSmazat));
                }
            }
        }

        public void Nacist(RezervaceDbContext db, FiltrTerminu termin, bool nacistCiselniky)
        {
            int? mistnostId = FiltrMistnosti?.Id;
            int? zamestnanecId = FiltrZamestnance?.Id;
            int? rezervaceId = VybranaRezervace?.RezervaceId;

            if (nacistCiselniky)
            {
                var mistnosti = db.Mistnosti.AsNoTracking()
                    .OrderBy(m => m.NazevMistnosti).ThenBy(m => m.MistnostiId)
                    .Select(m => new PolozkaFiltru(m.MistnostiId, m.NazevMistnosti)).ToList();
                var zamestnanci = db.Zamestnanci.AsNoTracking()
                    .OrderBy(z => z.Prijmeni).ThenBy(z => z.Jmeno).ThenBy(z => z.ZamestnanciId)
                    .Select(z => new PolozkaFiltru(z.ZamestnanciId, z.Jmeno + " " + z.Prijmeni)).ToList();

                mistnosti.Insert(0, new(null, "Všechny"));
                zamestnanci.Insert(0, new(null, "Všichni"));
                SetProperty(ref _mistnosti, mistnosti, nameof(Mistnosti));
                SetProperty(ref _zamestnanci, zamestnanci, nameof(Zamestnanci));
                FiltrMistnosti = mistnosti.FirstOrDefault(m => m.Id == mistnostId) ?? mistnosti[0];
                FiltrZamestnance = zamestnanci.FirstOrDefault(z => z.Id == zamestnanecId) ?? zamestnanci[0];
            }

            var nyni = DateTime.Now;
            IQueryable<Rezervace> dotaz = db.Rezervace.AsNoTracking()
                .Include(r => r.Mistnost)
                .Include(r => r.Zamestnanec);

            dotaz = termin switch
            {
                FiltrTerminu.Budouci => dotaz.Where(r => r.CasOd > nyni),
                FiltrTerminu.Historie => dotaz.Where(r => r.CasDo <= nyni),
                _ => dotaz
            };

            if (FiltrMistnosti?.Id is int vybranaMistnostId)
                dotaz = dotaz.Where(r => r.MistnostiId == vybranaMistnostId);
            if (FiltrZamestnance?.Id is int vybranyZamestnanecId)
                dotaz = dotaz.Where(r => r.ZamestnanciId == vybranyZamestnanecId);

            var rezervace = termin == FiltrTerminu.Historie
                ? dotaz.OrderByDescending(r => r.CasOd)
                : dotaz.OrderBy(r => r.CasOd);

            var vysledky = rezervace.ThenBy(r => r.RezervaceId).ToList();
            SetProperty(ref _rezervace, vysledky, nameof(Rezervace));
            VybranaRezervace = vysledky.FirstOrDefault(r => r.RezervaceId == rezervaceId);
            OnPropertyChanged(nameof(PrazdnyPrehled));
        }
    }
}
