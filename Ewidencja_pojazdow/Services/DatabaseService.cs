using Ewidencja_pojazdow.Models;
using SQLite;

namespace Ewidencja_pojazdow.Services;

internal sealed class DatabaseService
{
    private static DatabaseService? _instance;

    public static DatabaseService Instance => _instance ??= new DatabaseService();

    public SQLiteConnection Connection { get; }

    private DatabaseService()
    {
        var databasePath = Path.Combine(FileSystem.AppDataDirectory, "ewidencja-pojazdow.db3");
        Connection = new SQLiteConnection(databasePath, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);

        Connection.CreateTable<PojazdRecord>();
        Connection.CreateTable<UzytkownikRecord>();
        Connection.CreateTable<WpisEwidencjiRecord>();
        Connection.CreateTable<TankowanieRecord>();
        Connection.CreateTable<LogAudytowyRecord>();
        Connection.CreateTable<PrzydzieleniePojazduRecord>();
        Connection.CreateTable<PlanowanaTrasaRecord>();

        SeedIfNeeded();
    }

    private void SeedIfNeeded()
    {
        if (Connection.Table<PojazdRecord>().Any())
        {
            return;
        }

        Connection.RunInTransaction(() =>
        {
            Connection.InsertAll(new[]
            {
                new PojazdRecord { Id = 1, Marka = "Toyota", Model = "Corolla", NumerRejestracyjny = "WA 12345", AktualnyStanLicznika = 45290 },
                new PojazdRecord { Id = 2, Marka = "Ford", Model = "Transit", NumerRejestracyjny = "WA 67890", AktualnyStanLicznika = 78135 },
                new PojazdRecord { Id = 3, Marka = "Volkswagen", Model = "Passat", NumerRejestracyjny = "GD 54321", AktualnyStanLicznika = 23812 }
            });

            Connection.InsertAll(CreateUsers());

            Connection.InsertAll(new[]
            {
                new WpisEwidencjiRecord
                {
                    Id = 1,
                    PojazdId = 1,
                    Data = DateTime.Today.AddDays(-1),
                    WlascicielLogin = "jan",
                    Kierowca = "Jan Kowalski",
                    CelPodrozy = "Spotkanie z klientem",
                    Trasa = "Warszawa - Krakow",
                    StanLicznikaStart = 45000,
                    StanLicznikaKoniec = 45290,
                    CzyPominietoWczesniejszaTrase = false
                },
                new WpisEwidencjiRecord
                {
                    Id = 2,
                    PojazdId = 2,
                    Data = DateTime.Today.AddDays(-3),
                    WlascicielLogin = "anna",
                    Kierowca = "Anna Nowak",
                    CelPodrozy = "Dostawa towaru",
                    Trasa = "Warszawa - Lodz",
                    StanLicznikaStart = 78000,
                    StanLicznikaKoniec = 78135,
                    CzyPominietoWczesniejszaTrase = false
                },
                new WpisEwidencjiRecord
                {
                    Id = 3,
                    PojazdId = 3,
                    Data = DateTime.Today,
                    WlascicielLogin = "jan",
                    Kierowca = "Piotr Wisniewski",
                    CelPodrozy = "Delegacja sluzbowa",
                    Trasa = "Gdansk - Poznan",
                    StanLicznikaStart = 23500,
                    StanLicznikaKoniec = 23812,
                    CzyPominietoWczesniejszaTrase = true
                }
            });

            Connection.InsertAll(new[]
            {
                new TankowanieRecord
                {
                    Id = 1,
                    PracownikLogin = "jan",
                    PojazadId = 1,
                    Data = DateTime.Today.AddDays(-1),
                    Litry = 32.5m,
                    Kwota = 219.90m
                },
                new TankowanieRecord
                {
                    Id = 2,
                    PracownikLogin = "anna",
                    PojazadId = 2,
                    Data = DateTime.Today.AddDays(-2),
                    Litry = 45.1m,
                    Kwota = 304.43m
                }
            });

            Connection.InsertAll(new[]
            {
                new PrzydzieleniePojazduRecord { Id = 1, PracownikId = 1, PojazadId = 1, ManagerLogin = "kierownik", CzeDomyslny = true, DataPrzydzielenia = DateTime.Today.AddDays(-30) },
                new PrzydzieleniePojazduRecord { Id = 2, PracownikId = 2, PojazadId = 2, ManagerLogin = "kierownik", CzeDomyslny = true, DataPrzydzielenia = DateTime.Today.AddDays(-30) },
                new PrzydzieleniePojazduRecord { Id = 3, PracownikId = 1, PojazadId = 3, ManagerLogin = "kierownik", CzeDomyslny = false, DataPrzydzielenia = DateTime.Today.AddDays(1) }
            });

            Connection.InsertAll(new[]
            {
                new PlanowanaTrasaRecord
                {
                    Id = 1,
                    PracownikLogin = "jan",
                    ManagerLogin = "kierownik",
                    PojazdId = 3,
                    Data = DateTime.Today.AddDays(1),
                    CelPodrozy = "Wizyta u kontrahenta",
                    Trasa = "Warszawa - Radom",
                    CzyZrealizowana = false
                }
            });
        });
    }

    private static IEnumerable<UzytkownikRecord> CreateUsers()
    {
        return new[]
        {
            CreateUser(1, "jan", "1234", "Jan Kowalski", RolaUzytkownika.Pracownik, 1),
            CreateUser(2, "anna", "1234", "Anna Nowak", RolaUzytkownika.Pracownik, 2),
            CreateUser(3, "ksiegowa", "1234", "Maria Zielinska", RolaUzytkownika.Ksiegowa, null),
            CreateUser(4, "kierownik", "1234", "Pawel Kierownik", RolaUzytkownika.Kierownik, null)
        };
    }

    private static UzytkownikRecord CreateUser(int id, string login, string password, string fullName, RolaUzytkownika role, int? defaultVehicleId)
    {
        var (hash, salt) = PasswordHasher.HashPassword(password);

        return new UzytkownikRecord
        {
            Id = id,
            Login = login,
            HasloHash = hash,
            HasloSalt = salt,
            ImieNazwisko = fullName,
            Rola = role,
            DomyslnyPojazadId = defaultVehicleId
        };
    }
}

[Table("Pojazdy")]
internal sealed class PojazdRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Marka { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string NumerRejestracyjny { get; set; } = string.Empty;
    public int AktualnyStanLicznika { get; set; }
}

[Table("Uzytkownicy")]
internal sealed class UzytkownikRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    [Unique]
    public string Login { get; set; } = string.Empty;
    public string HasloHash { get; set; } = string.Empty;
    public string HasloSalt { get; set; } = string.Empty;
    public string ImieNazwisko { get; set; } = string.Empty;
    public RolaUzytkownika Rola { get; set; }
    public int? DomyslnyPojazadId { get; set; }
}

[Table("WpisyEwidencji")]
internal sealed class WpisEwidencjiRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string WlascicielLogin { get; set; } = string.Empty;
    public int PojazdId { get; set; }
    public DateTime Data { get; set; }
    public string Kierowca { get; set; } = string.Empty;
    public string CelPodrozy { get; set; } = string.Empty;
    public string Trasa { get; set; } = string.Empty;
    public int StanLicznikaStart { get; set; }
    public int StanLicznikaKoniec { get; set; }
    public bool CzyPominietoWczesniejszaTrase { get; set; }
}

[Table("Tankowania")]
internal sealed class TankowanieRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string PracownikLogin { get; set; } = string.Empty;
    public int PojazadId { get; set; }
    public DateTime Data { get; set; }
    public decimal Litry { get; set; }
    public decimal Kwota { get; set; }
}

[Table("LogiAudytowe")]
internal sealed class LogAudytowyRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Akcja { get; set; } = string.Empty;
    public string Opis { get; set; } = string.Empty;
    public string UzytkownikLogin { get; set; } = string.Empty;
    public DateTime Data { get; set; }
    public string TypRekordu { get; set; } = string.Empty;
}

[Table("PrzydzieleniaPojazdow")]
internal sealed class PrzydzieleniePojazduRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int PracownikId { get; set; }
    public int PojazadId { get; set; }
    public string ManagerLogin { get; set; } = string.Empty;
    public bool CzeDomyslny { get; set; }
    public DateTime DataPrzydzielenia { get; set; }
}

[Table("PlanowaneTrasy")]
internal sealed class PlanowanaTrasaRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string PracownikLogin { get; set; } = string.Empty;
    public string ManagerLogin { get; set; } = string.Empty;
    public int PojazdId { get; set; }
    public DateTime Data { get; set; }
    public string CelPodrozy { get; set; } = string.Empty;
    public string Trasa { get; set; } = string.Empty;
    public bool CzyZrealizowana { get; set; }
}