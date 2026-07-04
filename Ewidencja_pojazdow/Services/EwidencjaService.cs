using Ewidencja_pojazdow.Models;
using FluentValidation;
using SQLite;

namespace Ewidencja_pojazdow.Services;

public class EwidencjaService
{
    private static EwidencjaService? _instance;
    public static EwidencjaService Instance => _instance ??= new EwidencjaService();

    private readonly SQLiteConnection _connection;
    private readonly object _syncRoot = new();

    private EwidencjaService()
    {
        _connection = DatabaseService.Instance.Connection;
    }

    public IReadOnlyList<Pojazd> PobierzPojazdy()
    {
        lock (_syncRoot)
        {
            return _connection.Table<PojazdRecord>()
                .ToList()
                .OrderBy(p => p.Marka)
                .ThenBy(p => p.Model)
                .ThenBy(p => p.NumerRejestracyjny)
                .Select(MapPojazd)
                .ToList()
                .AsReadOnly();
        }
    }

    public IReadOnlyList<WpisEwidencji> PobierzWpisy() => PobierzWpisyInternal(null);

    public IReadOnlyList<WpisEwidencji> PobierzWpisyDlaUzytkownika(Uzytkownik user)
    {
        if (user.Rola is RolaUzytkownika.Ksiegowa or RolaUzytkownika.Kierownik)
        {
            return PobierzWpisy();
        }

        return PobierzWpisyInternal(user.Login);
    }

    public WpisEwidencji? PobierzWpisPoId(int id)
    {
        lock (_syncRoot)
        {
            var record = _connection.Find<WpisEwidencjiRecord>(id);
            return record is null ? null : MapWpis(record, GetVehicleLookup());
        }
    }

    public void DodajWpis(WpisEwidencji wpis)
    {
        lock (_syncRoot)
        {
            var record = ToRecord(wpis);
            ValidateWpisBusinessRules(record, null);
            _connection.Insert(record);
            wpis.Id = record.Id;
            UaktualnijStanLicznika(record.PojazdId);
            OznaczPowiazanaPlanowanaTraseJakoZrealizowana(record);
            DodajLogAudytowyInternal(new LogAudytowy
            {
                Akcja = "Dodaj",
                Opis = $"Przejazd: {record.Trasa} ({record.StanLicznikaStart}-{record.StanLicznikaKoniec})",
                UzytkownikLogin = record.WlascicielLogin,
                TypRekordu = nameof(WpisEwidencji)
            });
        }
    }

    public bool AktualizujWpis(WpisEwidencji wpis)
    {
        lock (_syncRoot)
        {
            var existing = _connection.Find<WpisEwidencjiRecord>(wpis.Id);
            if (existing is null)
            {
                return false;
            }

            var record = ToRecord(wpis);
            ValidateWpisBusinessRules(record, record.Id);
            _connection.Update(record);
            UaktualnijStanLicznika(existing.PojazdId);
            if (existing.PojazdId != record.PojazdId)
            {
                UaktualnijStanLicznika(record.PojazdId);
            }

            DodajLogAudytowyInternal(new LogAudytowy
            {
                Akcja = "Edycja",
                Opis = $"Zmieniono przejazd #{record.Id}",
                UzytkownikLogin = record.WlascicielLogin,
                TypRekordu = nameof(WpisEwidencji)
            });
            return true;
        }
    }

    public int SumaKmMiesiacDlaUzytkownika(Uzytkownik user)
    {
        var poczatekMiesiaca = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        return PobierzWpisyDlaUzytkownika(user)
            .Where(w => w.Data >= poczatekMiesiaca)
            .Sum(w => w.PrzebytaOdleglosc);
    }

    public int LiczbaWpisowDlaUzytkownika(Uzytkownik user) => PobierzWpisyDlaUzytkownika(user).Count;

    public int SumaKmMiesiac()
    {
        var poczatekMiesiaca = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        return PobierzWpisy().Where(w => w.Data >= poczatekMiesiaca).Sum(w => w.PrzebytaOdleglosc);
    }

    public int LiczbaWpisow() => PobierzWpisy().Count;

    public Pojazd? PobierzPojazadDomyslnyDlaPracownika(int pracownikId)
    {
        lock (_syncRoot)
        {
            var assignment = _connection.Table<PrzydzieleniePojazduRecord>()
                .ToList()
                .Where(p => p.PracownikId == pracownikId && p.CzeDomyslny)
                .OrderByDescending(p => p.DataPrzydzielenia)
                .FirstOrDefault();

            if (assignment is null)
            {
                return null;
            }

            var vehicle = _connection.Find<PojazdRecord>(assignment.PojazadId);
            return vehicle is null ? null : MapPojazd(vehicle);
        }
    }

    public Pojazd? PobierzPojazdNaDzien(int pracownikId, DateTime data)
    {
        lock (_syncRoot)
        {
            var assignment = _connection.Table<PrzydzieleniePojazduRecord>()
                .ToList()
                .Where(p => p.PracownikId == pracownikId && !p.CzeDomyslny && p.DataPrzydzielenia.Date == data.Date)
                .OrderByDescending(p => p.Id)
                .FirstOrDefault();

            if (assignment is not null)
            {
                var dailyVehicle = _connection.Find<PojazdRecord>(assignment.PojazadId);
                return dailyVehicle is null ? null : MapPojazd(dailyVehicle);
            }

            return PobierzPojazadDomyslnyDlaPracownika(pracownikId);
        }
    }

    public IReadOnlyList<Pojazd> PobierzPojazdy(int pracownikId)
    {
        lock (_syncRoot)
        {
            var vehicleIds = _connection.Table<PrzydzieleniePojazduRecord>()
                .ToList()
                .Where(p => p.PracownikId == pracownikId)
                .Select(p => p.PojazadId)
                .Distinct()
                .ToHashSet();

            return _connection.Table<PojazdRecord>()
                .ToList()
                .Where(p => vehicleIds.Contains(p.Id))
                .Select(MapPojazd)
                .ToList()
                .AsReadOnly();
        }
    }

    public void DodajTankowanie(Tankowanie tankowanie)
    {
        lock (_syncRoot)
        {
            var record = ToRecord(tankowanie);
            ValidateTankowanieBusinessRules(record);
            _connection.Insert(record);
            tankowanie.Id = record.Id;
            DodajLogAudytowyInternal(new LogAudytowy
            {
                Akcja = "Dodaj",
                Opis = $"Tankowanie: {record.Litry:F2} L za {record.Kwota:F2} PLN",
                UzytkownikLogin = record.PracownikLogin,
                TypRekordu = nameof(Tankowanie)
            });
        }
    }

    public IReadOnlyList<Tankowanie> PobierzTankowania()
    {
        lock (_syncRoot)
        {
            var lookup = GetVehicleLookup();
            return _connection.Table<TankowanieRecord>()
                .ToList()
                .OrderByDescending(t => t.Data)
                .ThenByDescending(t => t.Id)
                .Select(record => MapTankowanie(record, lookup))
                .ToList()
                .AsReadOnly();
        }
    }

    public IReadOnlyList<Tankowanie> PobierzTankowaniaDlaPojazdu(int pojazadId) =>
        PobierzTankowania().Where(t => t.PojazadId == pojazadId).ToList().AsReadOnly();

    public IReadOnlyList<Tankowanie> PobierzTankowaniaDlaPracownika(string pracownikLogin) =>
        PobierzTankowania()
            .Where(t => string.Equals(t.PracownikLogin, pracownikLogin, StringComparison.OrdinalIgnoreCase))
            .ToList()
            .AsReadOnly();

    public IReadOnlyList<Tankowanie> PobierzTankowaniaWidoczneDlaUzytkownika(Uzytkownik user)
    {
        if (user.Rola is RolaUzytkownika.Ksiegowa or RolaUzytkownika.Kierownik)
        {
            return PobierzTankowania();
        }

        return PobierzTankowaniaDlaPracownika(user.Login);
    }

    public void DodajPojazd(Pojazd pojazd)
    {
        lock (_syncRoot)
        {
            Pojazd.ValidateAndThrow(pojazd);

            var normalizedRegistration = pojazd.NumerRejestracyjny.Trim();
            var exists = _connection.Table<PojazdRecord>()
                .ToList()
                .Any(p => string.Equals(p.NumerRejestracyjny, normalizedRegistration, StringComparison.OrdinalIgnoreCase));

            if (exists)
            {
                throw new ValidationException("Pojazd o podanym numerze rejestracyjnym juz istnieje.");
            }

            var record = new PojazdRecord
            {
                Marka = pojazd.Marka.Trim(),
                Model = pojazd.Model.Trim(),
                NumerRejestracyjny = normalizedRegistration,
                AktualnyStanLicznika = pojazd.AktualnyStanLicznika
            };

            _connection.Insert(record);
            pojazd.Id = record.Id;

            DodajLogAudytowyInternal(new LogAudytowy
            {
                Akcja = "Dodaj",
                Opis = $"Dodano pojazd {record.Marka} {record.Model} ({record.NumerRejestracyjny})",
                UzytkownikLogin = AuthService.Instance.ZalogowanyUzytkownik?.Login ?? "system",
                TypRekordu = nameof(Pojazd)
            });
        }
    }

    public void DodajPrzydzieleniePojazdu(PrzydzieleniePojazdu przydzielenie)
    {
        lock (_syncRoot)
        {
            PrzydzieleniePojazdu.ValidateAndThrow(przydzielenie);

            if (_connection.Find<PojazdRecord>(przydzielenie.PojazadId) is null)
            {
                throw new ValidationException("Wybrany pojazd nie istnieje.");
            }

            if (_connection.Find<UzytkownikRecord>(przydzielenie.PracownikId) is null)
            {
                throw new ValidationException("Wybrany pracownik nie istnieje.");
            }

            if (!przydzielenie.CzeDomyslny)
            {
                var dailyAssignments = _connection.Table<PrzydzieleniePojazduRecord>()
                    .ToList()
                    .Where(p => p.PracownikId == przydzielenie.PracownikId && !p.CzeDomyslny && p.DataPrzydzielenia.Date == przydzielenie.DataPrzydzielenia.Date)
                    .ToList();

                foreach (var existing in dailyAssignments)
                {
                    _connection.Delete(existing);
                }
            }

            var record = new PrzydzieleniePojazduRecord
            {
                PracownikId = przydzielenie.PracownikId,
                PojazadId = przydzielenie.PojazadId,
                ManagerLogin = przydzielenie.ManagerLogin.Trim(),
                CzeDomyslny = przydzielenie.CzeDomyslny,
                DataPrzydzielenia = przydzielenie.DataPrzydzielenia.Date
            };

            _connection.Insert(record);
            przydzielenie.Id = record.Id;
        }
    }

    public IReadOnlyList<PrzydzieleniePojazdu> PobierzPrzydzieleniaDlaPracownika(int pracownikId)
    {
        lock (_syncRoot)
        {
            return _connection.Table<PrzydzieleniePojazduRecord>()
                .ToList()
                .Where(p => p.PracownikId == pracownikId)
                .OrderByDescending(p => p.DataPrzydzielenia)
                .ThenByDescending(p => p.Id)
                .Select(record => new PrzydzieleniePojazdu
                {
                    Id = record.Id,
                    PracownikId = record.PracownikId,
                    PojazadId = record.PojazadId,
                    ManagerLogin = record.ManagerLogin,
                    CzeDomyslny = record.CzeDomyslny,
                    DataPrzydzielenia = record.DataPrzydzielenia
                })
                .ToList()
                .AsReadOnly();
        }
    }

    public void DodajPlanowanaTrase(PlanowanaTrasa planowanaTrasa)
    {
        lock (_syncRoot)
        {
            PlanowanaTrasa.ValidateAndThrow(planowanaTrasa);

            var user = AuthService.Instance.PobierzUzytkownikaPoLogin(planowanaTrasa.PracownikLogin);
            if (user is null || user.Rola != RolaUzytkownika.Pracownik)
            {
                throw new ValidationException("Planowana trase mozna przypisac tylko pracownikowi.");
            }

            if (_connection.Find<PojazdRecord>(planowanaTrasa.PojazdId) is null)
            {
                throw new ValidationException("Wybrany pojazd nie istnieje.");
            }

            var record = new PlanowanaTrasaRecord
            {
                PracownikLogin = planowanaTrasa.PracownikLogin.Trim(),
                ManagerLogin = planowanaTrasa.ManagerLogin.Trim(),
                PojazdId = planowanaTrasa.PojazdId,
                Data = planowanaTrasa.Data.Date,
                CelPodrozy = planowanaTrasa.CelPodrozy.Trim(),
                Trasa = planowanaTrasa.Trasa.Trim(),
                CzyZrealizowana = planowanaTrasa.CzyZrealizowana
            };

            _connection.Insert(record);
            planowanaTrasa.Id = record.Id;

            DodajPrzydzieleniePojazdu(new PrzydzieleniePojazdu
            {
                PracownikId = user.Id,
                PojazadId = planowanaTrasa.PojazdId,
                ManagerLogin = planowanaTrasa.ManagerLogin,
                CzeDomyslny = false,
                DataPrzydzielenia = planowanaTrasa.Data.Date
            });

            DodajLogAudytowyInternal(new LogAudytowy
            {
                Akcja = "Planowanie",
                Opis = $"Zaplanowano trase {record.Trasa} dla {record.PracownikLogin}",
                UzytkownikLogin = record.ManagerLogin,
                TypRekordu = nameof(PlanowanaTrasa)
            });
        }
    }

    public IReadOnlyList<PlanowanaTrasa> PobierzPlanowaneTrasyDlaUzytkownika(Uzytkownik user)
    {
        lock (_syncRoot)
        {
            var records = _connection.Table<PlanowanaTrasaRecord>().ToList();
            if (user.Rola == RolaUzytkownika.Pracownik)
            {
                records = records
                    .Where(p => string.Equals(p.PracownikLogin, user.Login, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            var vehicleLookup = GetVehicleLookup();
            return records
                .OrderBy(p => p.CzyZrealizowana)
                .ThenBy(p => p.Data)
                .ThenBy(p => p.Id)
                .Select(record => MapPlanowanaTrasa(record, vehicleLookup))
                .ToList()
                .AsReadOnly();
        }
    }

    public IReadOnlyList<LogAudytowy> PobierzLogiAudytowe()
    {
        lock (_syncRoot)
        {
            return _connection.Table<LogAudytowyRecord>()
                .ToList()
                .OrderByDescending(l => l.Data)
                .ThenByDescending(l => l.Id)
                .Select(record => new LogAudytowy
                {
                    Id = record.Id,
                    Akcja = record.Akcja,
                    Opis = record.Opis,
                    UzytkownikLogin = record.UzytkownikLogin,
                    Data = record.Data,
                    TypRekordu = record.TypRekordu
                })
                .ToList()
                .AsReadOnly();
        }
    }

    public void DodajLogAudytowy(LogAudytowy log)
    {
        lock (_syncRoot)
        {
            DodajLogAudytowyInternal(log);
        }
    }

    public void AktualizujLogAudytowy(LogAudytowy log)
    {
        lock (_syncRoot)
        {
            LogAudytowy.ValidateAndThrow(log);
            var existing = _connection.Find<LogAudytowyRecord>(log.Id);
            if (existing is null)
            {
                return;
            }

            existing.Akcja = log.Akcja.Trim();
            existing.Opis = log.Opis.Trim();
            existing.UzytkownikLogin = log.UzytkownikLogin.Trim();
            existing.TypRekordu = log.TypRekordu.Trim();
            _connection.Update(existing);
        }
    }

    public decimal ObliczSrednieSpalanieZaTrybe(int pojazadId, DateTime dataOd, DateTime dataDo)
    {
        var wpisy = PobierzWpisy()
            .Where(w => w.PojazdId == pojazadId && w.Data.Date >= dataOd.Date && w.Data.Date <= dataDo.Date)
            .ToList();
        var tankowania = PobierzTankowania()
            .Where(t => t.PojazadId == pojazadId && t.Data.Date >= dataOd.Date && t.Data.Date <= dataDo.Date)
            .ToList();

        var laczneKm = wpisy.Sum(w => w.PrzebytaOdleglosc);
        var laczneLitry = tankowania.Sum(t => t.Litry);

        if (laczneKm <= 0 || laczneLitry <= 0)
        {
            return 0;
        }

        return Math.Round((100m * laczneLitry) / laczneKm, 2);
    }

    public decimal ObliczSrednieSpalanieDlaPracownika(string pracownikLogin)
    {
        var przejazdy = PobierzWpisy()
            .Where(w => string.Equals(w.WlascicielLogin, pracownikLogin, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var tankowania = PobierzTankowaniaDlaPracownika(pracownikLogin).ToList();

        var laczneKm = przejazdy.Sum(w => w.PrzebytaOdleglosc);
        var laczneLitry = tankowania.Sum(t => t.Litry);
        if (laczneKm <= 0 || laczneLitry <= 0)
        {
            return 0;
        }

        return Math.Round((100m * laczneLitry) / laczneKm, 2);
    }

    public decimal PobierzKosztTankowanDlaPracownika(string pracownikLogin)
    {
        return PobierzTankowaniaDlaPracownika(pracownikLogin).Sum(t => t.Kwota);
    }

    private IReadOnlyList<WpisEwidencji> PobierzWpisyInternal(string? ownerLogin)
    {
        lock (_syncRoot)
        {
            var records = _connection.Table<WpisEwidencjiRecord>().ToList();
            if (!string.IsNullOrWhiteSpace(ownerLogin))
            {
                records = records
                    .Where(w => string.Equals(w.WlascicielLogin, ownerLogin, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            var vehicleLookup = GetVehicleLookup();
            return records
                .OrderByDescending(w => w.Data)
                .ThenByDescending(w => w.Id)
                .Select(record => MapWpis(record, vehicleLookup))
                .ToList()
                .AsReadOnly();
        }
    }

    private Dictionary<int, Pojazd> GetVehicleLookup()
    {
        return _connection.Table<PojazdRecord>()
            .ToList()
            .Select(MapPojazd)
            .ToDictionary(p => p.Id);
    }

    private static Pojazd MapPojazd(PojazdRecord record)
    {
        return new Pojazd
        {
            Id = record.Id,
            Marka = record.Marka,
            Model = record.Model,
            NumerRejestracyjny = record.NumerRejestracyjny,
            AktualnyStanLicznika = record.AktualnyStanLicznika
        };
    }

    private static WpisEwidencji MapWpis(WpisEwidencjiRecord record, IReadOnlyDictionary<int, Pojazd> vehicleLookup)
    {
        vehicleLookup.TryGetValue(record.PojazdId, out var pojazd);
        return new WpisEwidencji
        {
            Id = record.Id,
            WlascicielLogin = record.WlascicielLogin,
            PojazdId = record.PojazdId,
            Pojazd = pojazd,
            Data = record.Data,
            Kierowca = record.Kierowca,
            CelPodrozy = record.CelPodrozy,
            Trasa = record.Trasa,
            StanLicznikaStart = record.StanLicznikaStart,
            StanLicznikaKoniec = record.StanLicznikaKoniec,
            CzyPominietoWczesniejszaTrase = record.CzyPominietoWczesniejszaTrase
        };
    }

    private static Tankowanie MapTankowanie(TankowanieRecord record, IReadOnlyDictionary<int, Pojazd> vehicleLookup)
    {
        vehicleLookup.TryGetValue(record.PojazadId, out var pojazd);
        return new Tankowanie
        {
            Id = record.Id,
            PracownikLogin = record.PracownikLogin,
            PojazadId = record.PojazadId,
            Pojazd = pojazd,
            Data = record.Data,
            Litry = record.Litry,
            Kwota = record.Kwota
        };
    }

    private static PlanowanaTrasa MapPlanowanaTrasa(PlanowanaTrasaRecord record, IReadOnlyDictionary<int, Pojazd> vehicleLookup)
    {
        vehicleLookup.TryGetValue(record.PojazdId, out var pojazd);
        return new PlanowanaTrasa
        {
            Id = record.Id,
            PracownikLogin = record.PracownikLogin,
            ManagerLogin = record.ManagerLogin,
            PojazdId = record.PojazdId,
            Pojazd = pojazd,
            Data = record.Data,
            CelPodrozy = record.CelPodrozy,
            Trasa = record.Trasa,
            CzyZrealizowana = record.CzyZrealizowana
        };
    }

    private static WpisEwidencjiRecord ToRecord(WpisEwidencji wpis)
    {
        if (wpis.PojazdId <= 0 && wpis.Pojazd is not null)
        {
            wpis.PojazdId = wpis.Pojazd.Id;
        }

        wpis.WlascicielLogin = wpis.WlascicielLogin.Trim();
        wpis.Kierowca = wpis.Kierowca.Trim();
        wpis.CelPodrozy = wpis.CelPodrozy.Trim();
        wpis.Trasa = wpis.Trasa.Trim();
        wpis.Data = wpis.Data.Date;
        WpisEwidencji.ValidateAndThrow(wpis);

        return new WpisEwidencjiRecord
        {
            Id = wpis.Id,
            WlascicielLogin = wpis.WlascicielLogin,
            PojazdId = wpis.PojazdId,
            Data = wpis.Data,
            Kierowca = wpis.Kierowca,
            CelPodrozy = wpis.CelPodrozy,
            Trasa = wpis.Trasa,
            StanLicznikaStart = wpis.StanLicznikaStart,
            StanLicznikaKoniec = wpis.StanLicznikaKoniec,
            CzyPominietoWczesniejszaTrase = wpis.CzyPominietoWczesniejszaTrase
        };
    }

    private static TankowanieRecord ToRecord(Tankowanie tankowanie)
    {
        if (tankowanie.PojazadId <= 0 && tankowanie.Pojazd is not null)
        {
            tankowanie.PojazadId = tankowanie.Pojazd.Id;
        }

        tankowanie.PracownikLogin = tankowanie.PracownikLogin.Trim();
        tankowanie.Data = tankowanie.Data.Date;
        Tankowanie.ValidateAndThrow(tankowanie);

        return new TankowanieRecord
        {
            Id = tankowanie.Id,
            PracownikLogin = tankowanie.PracownikLogin,
            PojazadId = tankowanie.PojazadId,
            Data = tankowanie.Data,
            Litry = tankowanie.Litry,
            Kwota = tankowanie.Kwota
        };
    }

    private void ValidateWpisBusinessRules(WpisEwidencjiRecord candidate, int? excludedRecordId)
    {
        if (_connection.Find<PojazdRecord>(candidate.PojazdId) is null)
        {
            throw new ValidationException("Wybrany pojazd nie istnieje.");
        }

        var entries = _connection.Table<WpisEwidencjiRecord>()
            .ToList()
            .Where(w => w.PojazdId == candidate.PojazdId && (!excludedRecordId.HasValue || w.Id != excludedRecordId.Value))
            .ToList();
        entries.Add(candidate);

        var orderedEntries = entries
            .OrderBy(w => w.Data)
            .ThenBy(w => w.Id == 0 ? int.MaxValue : w.Id)
            .ToList();

        for (var index = 1; index < orderedEntries.Count; index++)
        {
            var previous = orderedEntries[index - 1];
            var current = orderedEntries[index];

            if (current.CzyPominietoWczesniejszaTrase)
            {
                if (current.StanLicznikaStart < previous.StanLicznikaKoniec)
                {
                    throw new ValidationException("Po oznaczeniu brakujacej trasy licznik start nie moze byc mniejszy od ostatniego licznika koncowego.");
                }
            }
            else if (current.StanLicznikaStart != previous.StanLicznikaKoniec)
            {
                throw new ValidationException("Licznik start musi byc rowny licznikowi koniec poprzedniego wpisu dla tego pojazdu.");
            }
        }
    }

    private void ValidateTankowanieBusinessRules(TankowanieRecord candidate)
    {
        if (_connection.Find<PojazdRecord>(candidate.PojazadId) is null)
        {
            throw new ValidationException("Wybrany pojazd nie istnieje.");
        }

        var latestTripDate = _connection.Table<WpisEwidencjiRecord>()
            .ToList()
            .Where(w => w.PojazdId == candidate.PojazadId)
            .OrderByDescending(w => w.Data)
            .Select(w => w.Data)
            .FirstOrDefault();

        var latestFuelDate = _connection.Table<TankowanieRecord>()
            .ToList()
            .Where(t => t.PojazadId == candidate.PojazadId)
            .OrderByDescending(t => t.Data)
            .Select(t => t.Data)
            .FirstOrDefault();

        var latestKnownDate = new[] { latestTripDate, latestFuelDate }
            .Where(date => date != default)
            .DefaultIfEmpty(default)
            .Max();

        if (latestKnownDate != default && candidate.Data.Date < latestKnownDate.Date)
        {
            throw new ValidationException("Data tankowania nie moze byc wczesniejsza niz ostatni zapisany przejazd lub tankowanie dla pojazdu.");
        }
    }

    private void UaktualnijStanLicznika(int pojazdId)
    {
        var vehicle = _connection.Find<PojazdRecord>(pojazdId);
        if (vehicle is null)
        {
            return;
        }

        var latestOdometer = _connection.Table<WpisEwidencjiRecord>()
            .ToList()
            .Where(w => w.PojazdId == pojazdId)
            .OrderByDescending(w => w.Data)
            .ThenByDescending(w => w.Id)
            .Select(w => w.StanLicznikaKoniec)
            .FirstOrDefault();

        vehicle.AktualnyStanLicznika = Math.Max(vehicle.AktualnyStanLicznika, latestOdometer);
        _connection.Update(vehicle);
    }

    private void OznaczPowiazanaPlanowanaTraseJakoZrealizowana(WpisEwidencjiRecord wpis)
    {
        var plannedTrip = _connection.Table<PlanowanaTrasaRecord>()
            .ToList()
            .Where(p => !p.CzyZrealizowana
                && string.Equals(p.PracownikLogin, wpis.WlascicielLogin, StringComparison.OrdinalIgnoreCase)
                && p.PojazdId == wpis.PojazdId
                && p.Data.Date == wpis.Data.Date)
            .OrderBy(p => p.Id)
            .FirstOrDefault();

        if (plannedTrip is null)
        {
            return;
        }

        plannedTrip.CzyZrealizowana = true;
        _connection.Update(plannedTrip);
    }

    private void DodajLogAudytowyInternal(LogAudytowy log)
    {
        log.Data = DateTime.Now;
        LogAudytowy.ValidateAndThrow(log);

        var record = new LogAudytowyRecord
        {
            Akcja = log.Akcja.Trim(),
            Opis = log.Opis.Trim(),
            UzytkownikLogin = log.UzytkownikLogin.Trim(),
            Data = log.Data,
            TypRekordu = log.TypRekordu.Trim()
        };

        _connection.Insert(record);
        log.Id = record.Id;
    }
}
