using Ewidencja_pojazdow.Models;
using SQLite;

namespace Ewidencja_pojazdow.Services;

public class AuthService
{
    private static AuthService? _instance;
    public static AuthService Instance => _instance ??= new AuthService();

    private readonly SQLiteConnection _connection;

    private AuthService()
    {
        _connection = DatabaseService.Instance.Connection;
    }

    public Uzytkownik? ZalogowanyUzytkownik { get; private set; }

    public bool CzyZalogowany => ZalogowanyUzytkownik is not null;

    public bool CzyKsiegowa => ZalogowanyUzytkownik?.Rola == RolaUzytkownika.Ksiegowa;

    public bool CzyKierownik => ZalogowanyUzytkownik?.Rola == RolaUzytkownika.Kierownik;

    public bool CzyMozeWidziecWszystkieDane =>
        ZalogowanyUzytkownik?.Rola is RolaUzytkownika.Ksiegowa or RolaUzytkownika.Kierownik;

    public bool Zaloguj(string login, string haslo)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(haslo))
        {
            ZalogowanyUzytkownik = null;
            return false;
        }

        var normalizedLogin = login.Trim();
        var userRecord = _connection.Table<UzytkownikRecord>()
            .ToList()
            .FirstOrDefault(u => string.Equals(u.Login, normalizedLogin, StringComparison.OrdinalIgnoreCase));

        if (userRecord is null || !PasswordHasher.VerifyPassword(haslo, userRecord.HasloHash, userRecord.HasloSalt))
        {
            ZalogowanyUzytkownik = null;
            return false;
        }

        ZalogowanyUzytkownik = MapUser(userRecord);
        return true;
    }

    public IReadOnlyList<Uzytkownik> PobierzUzytkownikow()
    {
        return _connection.Table<UzytkownikRecord>()
            .ToList()
            .OrderBy(u => u.ImieNazwisko)
            .ThenBy(u => u.Login)
            .Select(MapUser)
            .ToList()
            .AsReadOnly();
    }

    public IReadOnlyList<Uzytkownik> PobierzPracownikow()
    {
        return _connection.Table<UzytkownikRecord>()
            .ToList()
            .Where(u => u.Rola == RolaUzytkownika.Pracownik)
            .OrderBy(u => u.ImieNazwisko)
            .ThenBy(u => u.Login)
            .Select(MapUser)
            .ToList()
            .AsReadOnly();
    }

    public Uzytkownik? PobierzUzytkownikaPoLogin(string login)
    {
        if (string.IsNullOrWhiteSpace(login))
        {
            return null;
        }

        var userRecord = _connection.Table<UzytkownikRecord>()
            .ToList()
            .FirstOrDefault(u => string.Equals(u.Login, login.Trim(), StringComparison.OrdinalIgnoreCase));

        return userRecord is null ? null : MapUser(userRecord);
    }

    public void Wyloguj()
    {
        ZalogowanyUzytkownik = null;
    }

    private static Uzytkownik MapUser(UzytkownikRecord record)
    {
        return new Uzytkownik
        {
            Id = record.Id,
            Login = record.Login,
            HasloHash = record.HasloHash,
            HasloSalt = record.HasloSalt,
            ImieNazwisko = record.ImieNazwisko,
            Rola = record.Rola,
            DomyslnyPojazadId = record.DomyslnyPojazadId
        };
    }
}
