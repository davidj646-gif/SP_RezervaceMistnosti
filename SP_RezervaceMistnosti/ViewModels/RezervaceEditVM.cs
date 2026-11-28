using DataEntity;
using DataEntity.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace SP_RezervaceMistnosti.ViewModels
{
    internal sealed class RezervaceEditVM : BaseVM
    {
        private static readonly string[] FormatyCasu = ["H:mm", "H:mm:ss", "H:mm:ss.FFFFFFF"];
        private readonly RezervaceDbContext _db;
        private readonly Rezervace _rezervace;
        private readonly DateTime _puvodniCasOd;
        private readonly DateTime _puvodniCasDo;
        private readonly int _puvodniMistnostId;
        private DateTime? _datumOd;
        private DateTime? _datumDo;
        private string _casOd;
        private string _casDo;
        private string _minimalniKapacita = "1";
        private IReadOnlyList<Mistnosti> _dostupneMistnosti = [];
        private Mistnosti? _vybranaMistnost;
        private Zamestnanci? _vybranyZamestnanec;
        private string _ucel;
        private string _stavHledani = string.Empty;
        private int? _preferovanaMistnostId;

        public RezervaceEditVM(RezervaceDbContext db, Rezervace? rezervace)
        {
            _db = db;
            var nyni = DateTime.Now;
            var zacatek = nyni.Date.AddHours(nyni.Hour + 1);
            _rezervace = rezervace ?? new Rezervace
            {
                CasOd = zacatek,
                CasDo = zacatek.AddHours(1)
            };
            _datumOd = _rezervace.CasOd.Date;
            _datumDo = _rezervace.CasDo.Date;
            _puvodniCasOd = _rezervace.CasOd;
            _puvodniCasDo = _rezervace.CasDo;
            _puvodniMistnostId = _rezervace.MistnostiId;
            _casOd = FormatovatCas(_rezervace.CasOd);
            _casDo = FormatovatCas(_rezervace.CasDo);
            _ucel = _rezervace.Ucel;
            _preferovanaMistnostId = rezervace?.MistnostiId;

            Zamestnanci = db.Zamestnanci.AsNoTracking()
                .OrderBy(z => z.Prijmeni).ThenBy(z => z.Jmeno).ThenBy(z => z.ZamestnanciId).ToList();
            _vybranyZamestnanec = Zamestnanci.FirstOrDefault(z => z.ZamestnanciId == rezervace?.ZamestnanciId);
        }

        public bool JeNova => _rezervace.RezervaceId == 0;
        public IReadOnlyList<Zamestnanci> Zamestnanci { get; }
        public IReadOnlyList<Mistnosti> DostupneMistnosti => _dostupneMistnosti;
        public string StavHledani => _stavHledani;

        public DateTime? DatumOd
        {
            get => _datumOd;
            set { if (SetProperty(ref _datumOd, value)) ZrusitVysledky(); }
        }

        public DateTime? DatumDo
        {
            get => _datumDo;
            set { if (SetProperty(ref _datumDo, value)) ZrusitVysledky(); }
        }

        public string CasOd
        {
            get => _casOd;
            set { if (SetProperty(ref _casOd, value)) ZrusitVysledky(); }
        }

        public string CasDo
        {
            get => _casDo;
            set { if (SetProperty(ref _casDo, value)) ZrusitVysledky(); }
        }

        public string MinimalniKapacita
        {
            get => _minimalniKapacita;
            set { if (SetProperty(ref _minimalniKapacita, value)) ZrusitVysledky(); }
        }

        public Mistnosti? VybranaMistnost
        {
            get => _vybranaMistnost;
            set
            {
                if (SetProperty(ref _vybranaMistnost, value) && value is not null)
                    _preferovanaMistnostId = value.MistnostiId;
            }
        }

        public Zamestnanci? VybranyZamestnanec
        {
            get => _vybranyZamestnanec;
            set => SetProperty(ref _vybranyZamestnanec, value);
        }

        public string Ucel
        {
            get => _ucel;
            set => SetProperty(ref _ucel, value);
        }

        public void VyhledatMistnosti()
        {
            var chyba = ZkontrolovatTermin(out var od, out var konec, out int kapacita);
            if (chyba is not null)
            {
                ZrusitVysledky(chyba);
                return;
            }

            var mistnosti = DotazNaDostupneMistnosti(od, konec, kapacita)
                .OrderBy(m => m.NazevMistnosti).ThenBy(m => m.MistnostiId).ToList();
            SetProperty(ref _dostupneMistnosti, mistnosti, nameof(DostupneMistnosti));
            VybranaMistnost = mistnosti.FirstOrDefault(m => m.MistnostiId == _preferovanaMistnostId);
            SetProperty(ref _stavHledani, mistnosti.Count == 0
                ? "Pro zadaný termín a kapacitu není žádná místnost dostupná."
                : string.Empty, nameof(StavHledani));
        }

        public string? PripravitUlozeni()
        {
            var chyba = ZkontrolovatTermin(out var od, out var konec, out int kapacita);
            if (chyba is not null)
                return chyba;

            if (VybranaMistnost is null)
                return "Vyhledejte dostupné místnosti a jednu vyberte.";
            if (VybranyZamestnanec is null)
                return "Vyberte zaměstnance.";
            if (string.IsNullOrWhiteSpace(Ucel))
                return "Vyplňte účel rezervace.";

            int mistnostId = VybranaMistnost.MistnostiId;
            if (!DotazNaDostupneMistnosti(od, konec, kapacita).Any(m => m.MistnostiId == mistnostId))
            {
                VyhledatMistnosti();
                return "Vybraná místnost už pro tento termín a kapacitu není dostupná.";
            }

            bool jeNova = JeNova;
            _rezervace.MistnostiId = mistnostId;
            _rezervace.ZamestnanciId = VybranyZamestnanec.ZamestnanciId;
            _rezervace.Ucel = Ucel.Trim();

            _rezervace.CasOd = od;
            _rezervace.CasDo = konec;

            if (jeNova && _db.Entry(_rezervace).State == EntityState.Detached)
            {
                _rezervace.DatumVytvoreni = DateTime.Now;
                _db.Rezervace.Add(_rezervace);
            }
            else if (!jeNova)
            {
                var entry = _db.Entry(_rezervace);
                entry.Property(r => r.CasOd).IsModified = od != _puvodniCasOd;
                entry.Property(r => r.CasDo).IsModified = konec != _puvodniCasDo;
            }

            return null;
        }

        private void ZrusitVysledky(string zprava = "Pro změněný termín nebo kapacitu znovu vyhledejte místnosti.")
        {
            SetProperty(ref _dostupneMistnosti, [], nameof(DostupneMistnosti));
            VybranaMistnost = null;
            SetProperty(ref _stavHledani, zprava, nameof(StavHledani));
        }

        private string? ZkontrolovatTermin(out DateTime od, out DateTime konec, out int kapacita)
        {
            od = default;
            konec = default;
            kapacita = default;
            if (DatumOd is null || DatumDo is null)
                return "Zadejte datum zahájení i ukončení.";
            if (!TimeOnly.TryParseExact(CasOd.Trim(), FormatyCasu, CultureInfo.InvariantCulture, DateTimeStyles.None, out var casOd) ||
                !TimeOnly.TryParseExact(CasDo.Trim(), FormatyCasu, CultureInfo.InvariantCulture, DateTimeStyles.None, out var casDo))
                return "Zadejte časy ve formátu HH:mm, například 09:30.";
            if (!int.TryParse(MinimalniKapacita, out kapacita) || kapacita < 1)
                return "Minimální kapacita musí být kladné celé číslo.";

            od = DatumOd.Value.Date.Add(casOd.ToTimeSpan());
            konec = DatumDo.Value.Date.Add(casDo.ToTimeSpan());
            if (JeNova && od <= DateTime.Now)
                return "Zahájení nové rezervace musí být v budoucnosti.";

            bool bezeZmenyTerminu = !JeNova && od == _puvodniCasOd && konec == _puvodniCasDo;
            if (!bezeZmenyTerminu && konec <= od)
                return "Ukončení musí být pozdější než zahájení.";
            if (!bezeZmenyTerminu && konec - od > TimeSpan.FromHours(8))
                return "Rezervace smí trvat nejvýše 8 hodin.";
            return null;
        }

        private IQueryable<Mistnosti> DotazNaDostupneMistnosti(DateTime od, DateTime konec, int kapacita)
        {
            var rezervaceId = _rezervace.RezervaceId;
            var mistnosti = _db.Mistnosti.AsNoTracking().Where(m => m.Kapacita >= kapacita);

            // U historie bez původních časů lze upravit detail ve stávající místnosti.
            if (!JeNova && od == _puvodniCasOd && konec == _puvodniCasDo
                && (konec <= od || konec - od > TimeSpan.FromHours(8)))
                return mistnosti.Where(m => m.MistnostiId == _puvodniMistnostId);

            return mistnosti.Where(m => !_db.Rezervace.Any(r => r.RezervaceId != rezervaceId
                && r.MistnostiId == m.MistnostiId && r.CasOd < konec && od < r.CasDo));
        }

        private static string FormatovatCas(DateTime datum)
        {
            var format = datum.Ticks % TimeSpan.TicksPerMinute == 0 ? "HH:mm" : "HH:mm:ss.FFFFFFF";
            return datum.ToString(format, CultureInfo.InvariantCulture);
        }
    }
}
