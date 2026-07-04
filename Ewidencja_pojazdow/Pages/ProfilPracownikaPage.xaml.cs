using Ewidencja_pojazdow.Services;
using System.Globalization;

namespace Ewidencja_pojazdow.Pages;

public partial class ProfilPracownikaPage : ContentPage, IQueryAttributable
{
    private string? _pracownikLogin;

    public ProfilPracownikaPage()
    {
        InitializeComponent();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _pracownikLogin = null;

        if (query.TryGetValue("pracownikLogin", out var loginObj))
        {
            _pracownikLogin = Convert.ToString(loginObj, CultureInfo.InvariantCulture);
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (!AuthService.Instance.CzyMozeWidziecWszystkieDane)
        {
            _ = DisplayAlertAsync("Brak dostepu", "Tylko ksiegowa lub kierownik ma dostep do profilu pracownika.", "OK");
            _ = Shell.Current.GoToAsync("..");
            return;
        }

        if (string.IsNullOrWhiteSpace(_pracownikLogin))
        {
            _ = DisplayAlertAsync("Blad", "Pracownik nie został wybrany.", "OK");
            _ = Shell.Current.GoToAsync("..");
            return;
        }

        OdswiezDane();
    }

    private void OdswiezDane()
    {
        var service = EwidencjaService.Instance;
        var auth = AuthService.Instance;

        var pracownik = auth.PobierzUzytkownikaPoLogin(_pracownikLogin ?? string.Empty);
        if (pracownik is null || string.IsNullOrWhiteSpace(_pracownikLogin))
        {
            return;
        }

        LblImieNazwisko.Text = pracownik.ImieNazwisko;
        LblLogin.Text = $"Login: {pracownik.Login}";

        var przejazdy = service.PobierzWpisy().Where(w => w.WlascicielLogin == _pracownikLogin).ToList();
        var tankowania = service.PobierzTankowaniaDlaPracownika(_pracownikLogin).ToList();
        var planowaneTrasy = service.PobierzPlanowaneTrasyDlaUzytkownika(pracownik).ToList();

        ListaPrzejazdy.ItemsSource = przejazdy;
        ListaTankowania.ItemsSource = tankowania;
        ListaPlanowaneTrasy.ItemsSource = planowaneTrasy;

        var lacneKm = przejazdy.Sum(w => w.PrzebytaOdleglosc);
        var lacneLitry = tankowania.Sum(t => t.Litry);
        var lacznaKwota = tankowania.Sum(t => t.Kwota);

        LblKmRazem.Text = $"{lacneKm} km";
        LblKosztPaliwa.Text = $"{lacznaKwota:F2} PLN";

        if (lacneLitry > 0 && lacneKm > 0)
        {
            var spalanie = (100m * lacneLitry) / lacneKm;
            LblSpalanieRazem.Text = $"{spalanie:F2} L/100km";
        }
        else
        {
            LblSpalanieRazem.Text = "— L/100km";
        }
    }
}
