using Ewidencja_pojazdow.Services;

namespace Ewidencja_pojazdow.Pages;

public partial class StatystykiPage : ContentPage
{
    private sealed class PracownikStatItem
    {
        public string Login { get; init; } = string.Empty;
        public string ImieNazwisko { get; init; } = string.Empty;
        public string KosztTankowanText { get; init; } = string.Empty;
        public string SrednieSpalanieText { get; init; } = string.Empty;
    }

    public StatystykiPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (!AuthService.Instance.CzyZalogowany)
        {
            _ = Shell.Current.GoToAsync("//LoginPage");
            return;
        }

        OdswiezDane();
    }

    private void OdswiezDane()
    {
        var service = EwidencjaService.Instance;

        var wpisy = service.PobierzWpisy();
        var tankowania = service.PobierzTankowania();

        var lacneKm = wpisy.Sum(w => w.PrzebytaOdleglosc);
        var lacneKwota = tankowania.Sum(t => t.Kwota);
        var lacneLitry = tankowania.Sum(t => t.Litry);

        LblLacznaLiczbaWpisow.Text = wpisy.Count.ToString();
        LblLacznaLiczbaKm.Text = $"{lacneKm} km";
        LblLacznaKwotaTankowania.Text = $"{lacneKwota:F2} PLN";
        LblLacznaLiczbaLitrow.Text = $"{lacneLitry:F2} L";

        var pracownicy = AuthService.Instance.PobierzPracownikow()
            .Select(user =>
            {
                var spalanie = service.ObliczSrednieSpalanieDlaPracownika(user.Login);
                return new PracownikStatItem
                {
                    Login = user.Login,
                    ImieNazwisko = user.ImieNazwisko,
                    KosztTankowanText = $"Paliwo: {service.PobierzKosztTankowanDlaPracownika(user.Login):F2} PLN",
                    SrednieSpalanieText = spalanie > 0
                        ? $"Srednie spalanie: {spalanie:F2} L/100km"
                        : "Srednie spalanie: brak danych"
                };
            })
            .OrderBy(p => p.ImieNazwisko)
            .ToList();

        ListaPracownikow.ItemsSource = pracownicy;
    }

    private async void OnPracownikSelected(object? sender, EventArgs e)
    {
        if (sender is Border border && border.BindingContext is PracownikStatItem pracownik)
        {
            await Shell.Current.GoToAsync($"{nameof(ProfilPracownikaPage)}?pracownikLogin={pracownik.Login}");
        }
    }
}
