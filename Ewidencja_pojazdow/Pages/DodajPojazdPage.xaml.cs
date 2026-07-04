using Ewidencja_pojazdow.Models;
using Ewidencja_pojazdow.Services;

namespace Ewidencja_pojazdow.Pages;

public partial class DodajPojazdPage : ContentPage
{
    public DodajPojazdPage()
    {
        InitializeComponent();
    }

    private async void OnDodajClicked(object? sender, EventArgs e)
    {
        if (!AuthService.Instance.CzyKsiegowa)
        {
            await DisplayAlertAsync("Brak dostepu", "Tylko ksiegowa moze dodawac pojazdy.", "OK");
            return;
        }

        if (!int.TryParse(EntryLicznik.Text, out var licznik) || licznik < 0)
        {
            await DisplayAlertAsync("Blad", "Podaj prawidlowy stan licznika.", "OK");
            return;
        }

        var pojazd = new Pojazd
        {
            Marka = EntryMarka.Text?.Trim() ?? string.Empty,
            Model = EntryModel.Text?.Trim() ?? string.Empty,
            NumerRejestracyjny = EntryRejestracja.Text?.Trim() ?? string.Empty,
            AktualnyStanLicznika = licznik
        };

        try
        {
            EwidencjaService.Instance.DodajPojazd(pojazd);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Blad walidacji", ex.Message, "OK");
            return;
        }

        await Shell.Current.GoToAsync("..");
    }
}
