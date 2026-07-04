using Ewidencja_pojazdow.Models;
using Ewidencja_pojazdow.Services;
using System.Globalization;

namespace Ewidencja_pojazdow.Pages;

public partial class DodajWpisPage : ContentPage, IQueryAttributable
{
    private int? _edytowanyWpisId;
    private Pojazd? _pojazdNaDzien;

    public DodajWpisPage()
    {
        InitializeComponent();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _edytowanyWpisId = null;

        if (query.TryGetValue("wpisId", out var wpisIdObj) &&
            int.TryParse(Convert.ToString(wpisIdObj, CultureInfo.InvariantCulture), out var wpisId))
        {
            _edytowanyWpisId = wpisId;
        }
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

        PickerPojazd.ItemsSource = EwidencjaService.Instance.PobierzPojazdy().ToList();

        if (_edytowanyWpisId.HasValue)
        {
            if (!AuthService.Instance.CzyKsiegowa)
            {
                _ = DisplayAlertAsync("Brak dostepu", "Tylko ksiegowa moze edytowac wpisy.", "OK");
                _ = Shell.Current.GoToAsync("..");
                return;
            }

            ZaladujWpisDoEdycji(_edytowanyWpisId.Value);
            return;
        }

        PrzygotujTrybDodawania(user);
    }

    private void PrzygotujTrybDodawania(Uzytkownik user)
    {
        Title = "Nowy Przejazd";
        UstawTekstPrzyciskuZapisu("Zapisz przejazd");

        PickerPojazd.SelectedIndex = -1;
        DatePickerData.Date = DateTime.Today;
        EntryCelPodrozy.Text = string.Empty;
        EntryTrasa.Text = string.Empty;
        EntryKmStart.Text = string.Empty;
        EntryKmKoniec.Text = string.Empty;
        CheckCzyPominietoTrase.IsChecked = false;
        LblLicznikHint.Text = string.Empty;
        LblOdleglosc.Text = "- km";
        LblOdleglosc.TextColor = (Color)Application.Current!.Resources["Primary"];

        if (user.Rola == RolaUzytkownika.Pracownik)
        {
            EntryKierowca.Text = user.ImieNazwisko;
            EntryKierowca.IsReadOnly = true;
            UstawDomyslneDanePojazdu(user);
        }
        else
        {
            EntryKierowca.Text = string.Empty;
            EntryKierowca.IsReadOnly = false;
        }
    }

    private void ZaladujWpisDoEdycji(int wpisId)
    {
        var wpis = EwidencjaService.Instance.PobierzWpisPoId(wpisId);
        if (wpis is null)
        {
            _ = DisplayAlertAsync("Blad", "Nie znaleziono wpisu do edycji.", "OK");
            _ = Shell.Current.GoToAsync("..");
            return;
        }

        Title = "Edycja Przejazdu";
        UstawTekstPrzyciskuZapisu("Zapisz zmiany");

        PickerPojazd.SelectedItem = EwidencjaService.Instance
            .PobierzPojazdy()
            .FirstOrDefault(p => p.Id == wpis.PojazdId);
        DatePickerData.Date = wpis.Data;
        EntryKierowca.Text = wpis.Kierowca;
        EntryKierowca.IsReadOnly = false;
        EntryCelPodrozy.Text = wpis.CelPodrozy;
        EntryTrasa.Text = wpis.Trasa;
        EntryKmStart.Text = wpis.StanLicznikaStart.ToString();
        EntryKmKoniec.Text = wpis.StanLicznikaKoniec.ToString();
        CheckCzyPominietoTrase.IsChecked = wpis.CzyPominietoWczesniejszaTrase;
        LblOdleglosc.Text = $"{wpis.PrzebytaOdleglosc} km";
        LblOdleglosc.TextColor = (Color)Application.Current!.Resources["Primary"];
    }

    private void OnDateChanged(object? sender, DateChangedEventArgs e)
    {
        var user = AuthService.Instance.ZalogowanyUzytkownik;
        if (user?.Rola == RolaUzytkownika.Pracownik && !_edytowanyWpisId.HasValue)
        {
            UstawDomyslneDanePojazdu(user);
        }
    }

    private void OnKmChanged(object? sender, TextChangedEventArgs e)
    {
        if (int.TryParse(EntryKmStart.Text, out int start) &&
            int.TryParse(EntryKmKoniec.Text, out int koniec))
        {
            int odleglosc = koniec - start;
            if (odleglosc >= 0)
            {
                LblOdleglosc.Text = $"{odleglosc} km";
                LblOdleglosc.TextColor = (Color)Application.Current!.Resources["Primary"];
            }
            else
            {
                LblOdleglosc.Text = "Błędna wartość";
                LblOdleglosc.TextColor = Colors.Red;
            }
        }
        else
        {
            LblOdleglosc.Text = "- km";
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

        if (string.IsNullOrWhiteSpace(EntryKierowca.Text))
        {
            await DisplayAlertAsync("Blad", "Podaj imie i nazwisko kierowcy.", "OK");
            return;
        }

        if (user.Rola == RolaUzytkownika.Pracownik &&
            !string.Equals(EntryKierowca.Text.Trim(), user.ImieNazwisko, StringComparison.OrdinalIgnoreCase))
        {
            await DisplayAlertAsync("Brak dostepu", "Pracownik moze dodawac tylko swoje przejazdy.", "OK");
            return;
        }

        if (!int.TryParse(EntryKmStart.Text, out int kmStart) ||
            !int.TryParse(EntryKmKoniec.Text, out int kmKoniec) ||
            kmKoniec <= kmStart)
        {
            await DisplayAlertAsync("Blad", "Podaj prawidlowe stany licznika (koniec musi byc wiekszy od startu).", "OK");
            return;
        }

        var wpis = new WpisEwidencji
        {
            Id                   = _edytowanyWpisId ?? 0,
            WlascicielLogin      = user.Login,
            PojazdId             = pojazd.Id,
            Pojazd               = pojazd,
            Data                 = DatePickerData.Date ?? DateTime.Today,
            Kierowca             = EntryKierowca.Text.Trim(),
            CelPodrozy           = EntryCelPodrozy.Text?.Trim() ?? string.Empty,
            Trasa                = EntryTrasa.Text?.Trim() ?? string.Empty,
            StanLicznikaStart    = kmStart,
            StanLicznikaKoniec   = kmKoniec,
            CzyPominietoWczesniejszaTrase = CheckCzyPominietoTrase.IsChecked
        };

        if (_edytowanyWpisId.HasValue)
        {
            if (!AuthService.Instance.CzyKsiegowa)
            {
                await DisplayAlertAsync("Brak dostepu", "Tylko ksiegowa moze edytowac wpisy.", "OK");
                return;
            }

            var wpisIstniejacy = EwidencjaService.Instance.PobierzWpisPoId(_edytowanyWpisId.Value);
            if (wpisIstniejacy is null)
            {
                await DisplayAlertAsync("Blad", "Nie znaleziono wpisu do edycji.", "OK");
                return;
            }

            wpis.WlascicielLogin = wpisIstniejacy.WlascicielLogin;
            try
            {
                EwidencjaService.Instance.AktualizujWpis(wpis);
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Blad walidacji", ex.Message, "OK");
                return;
            }
        }
        else
        {
            try
            {
                EwidencjaService.Instance.DodajWpis(wpis);
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Blad walidacji", ex.Message, "OK");
                return;
            }
        }

        await Shell.Current.GoToAsync("..");
    }

    private void UstawTekstPrzyciskuZapisu(string tekst)
    {
        if (FindByName("BtnZapisz") is Button przyciskZapisu)
        {
            przyciskZapisu.Text = tekst;
        }
    }

    private void UstawDomyslneDanePojazdu(Uzytkownik user)
    {
        _pojazdNaDzien = EwidencjaService.Instance.PobierzPojazdNaDzien(user.Id, DatePickerData.Date ?? DateTime.Today);
        if (_pojazdNaDzien is null)
        {
            PickerPojazd.SelectedIndex = -1;
            LblLicznikHint.Text = "Brak przydzielonego pojazdu na wybrany dzien.";
            return;
        }

        PickerPojazd.SelectedItem = EwidencjaService.Instance.PobierzPojazdy().FirstOrDefault(p => p.Id == _pojazdNaDzien.Id);
        EntryKmStart.Text = _pojazdNaDzien.AktualnyStanLicznika.ToString();
        LblLicznikHint.Text = $"Licznik start ustawiono na ostatni zapisany stan: {_pojazdNaDzien.AktualnyStanLicznika} km.";
    }
}
