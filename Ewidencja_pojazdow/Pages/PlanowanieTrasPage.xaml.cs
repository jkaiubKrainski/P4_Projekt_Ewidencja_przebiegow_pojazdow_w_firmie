using Ewidencja_pojazdow.Models;
using Ewidencja_pojazdow.Services;

namespace Ewidencja_pojazdow.Pages;

public partial class PlanowanieTrasPage : ContentPage
{
    public PlanowanieTrasPage()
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

        if (user.Rola is not (RolaUzytkownika.Kierownik or RolaUzytkownika.Ksiegowa))
        {
            _ = DisplayAlertAsync("Brak dostepu", "Ten ekran jest dostepny tylko dla kierownika lub ksiegowej.", "OK");
            _ = Shell.Current.GoToAsync("..");
            return;
        }

        BtnDodajPojazd.IsVisible = user.Rola == RolaUzytkownika.Ksiegowa;
        PickerPracownik.ItemsSource = AuthService.Instance.PobierzPracownikow().ToList();
        PickerPojazd.ItemsSource = EwidencjaService.Instance.PobierzPojazdy().ToList();
        DatePickerData.Date = DateTime.Today;
        ListaZaplanowanychTras.ItemsSource = EwidencjaService.Instance.PobierzPlanowaneTrasyDlaUzytkownika(user);
    }

    private async void OnZapiszClicked(object? sender, EventArgs e)
    {
        var manager = AuthService.Instance.ZalogowanyUzytkownik;
        if (manager is null)
        {
            await Shell.Current.GoToAsync("//LoginPage");
            return;
        }

        if (PickerPracownik.SelectedItem is not Uzytkownik pracownik)
        {
            await DisplayAlertAsync("Blad", "Wybierz pracownika.", "OK");
            return;
        }

        if (PickerPojazd.SelectedItem is not Pojazd pojazd)
        {
            await DisplayAlertAsync("Blad", "Wybierz pojazd.", "OK");
            return;
        }

        var plan = new PlanowanaTrasa
        {
            PracownikLogin = pracownik.Login,
            ManagerLogin = manager.Login,
            PojazdId = pojazd.Id,
            Pojazd = pojazd,
            Data = DatePickerData.Date ?? DateTime.Today,
            CelPodrozy = EntryCel.Text?.Trim() ?? string.Empty,
            Trasa = EntryTrasa.Text?.Trim() ?? string.Empty
        };

        try
        {
            EwidencjaService.Instance.DodajPlanowanaTrase(plan);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Blad walidacji", ex.Message, "OK");
            return;
        }

        EntryCel.Text = string.Empty;
        EntryTrasa.Text = string.Empty;
        ListaZaplanowanychTras.ItemsSource = EwidencjaService.Instance.PobierzPlanowaneTrasyDlaUzytkownika(manager);
    }

    private async void OnDodajPojazdClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(DodajPojazdPage));
    }
}
