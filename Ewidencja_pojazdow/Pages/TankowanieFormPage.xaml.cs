using Ewidencja_pojazdow.Models;
using Ewidencja_pojazdow.Services;
using System.Globalization;

namespace Ewidencja_pojazdow.Pages;

public partial class TankowanieFormPage : ContentPage
{
    public TankowanieFormPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        var user = AuthService.Instance.ZalogowanyUzytkownik;
        if (user is null)
        {
            _ = Shell.Current.GoToAsync("//LoginPage");
            return;
        }

        var service = EwidencjaService.Instance;
        IReadOnlyList<Pojazd> pojazdy;

        if (user.Rola == RolaUzytkownika.Pracownik)
        {
            pojazdy = service.PobierzPojazdy(user.Id);
        }
        else
        {
            pojazdy = service.PobierzPojazdy();
        }

        PickerPojazd.ItemsSource = pojazdy.ToList();
        DatePickerData.Date = DateTime.Today;
    }

    private void OnCenaZaLitrChanged(object? sender, TextChangedEventArgs e)
    {
        if (decimal.TryParse(EntryLitry.Text?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal litry) &&
            decimal.TryParse(EntryKwota.Text?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal kwota) &&
            litry > 0)
        {
            decimal cenaZaLitr = kwota / litry;
            LblCenaZaLitr.Text = $"{cenaZaLitr:F2} PLN/L";
        }
        else
        {
            LblCenaZaLitr.Text = "— PLN/L";
        }
    }

    private async void OnZapiszClicked(object? sender, EventArgs e)
    {
        var user = AuthService.Instance.ZalogowanyUzytkownik;
        if (user is null)
        {
            await Shell.Current.GoToAsync("//LoginPage");
            return;
        }

        if (PickerPojazd.SelectedItem is not Pojazd pojazd)
        {
            await DisplayAlertAsync("Blad", "Wybierz pojazd z listy.", "OK");
            return;
        }

        if (!decimal.TryParse(EntryLitry.Text?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal litry) || litry <= 0)
        {
            await DisplayAlertAsync("Blad", "Podaj prawidlowa liczbe litrow.", "OK");
            return;
        }

        if (!decimal.TryParse(EntryKwota.Text?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal kwota) || kwota <= 0)
        {
            await DisplayAlertAsync("Blad", "Podaj prawidlowa kwote.", "OK");
            return;
        }

        var tankowanie = new Tankowanie
        {
            PracownikLogin = user.Login,
            PojazadId = pojazd.Id,
            Pojazd = pojazd,
            Data = DatePickerData.Date ?? DateTime.Today,
            Litry = litry,
            Kwota = kwota
        };

        try
        {
            EwidencjaService.Instance.DodajTankowanie(tankowanie);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Blad walidacji", ex.Message, "OK");
            return;
        }

        await Shell.Current.GoToAsync("..");
    }
}
