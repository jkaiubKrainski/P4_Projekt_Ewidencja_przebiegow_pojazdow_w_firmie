using Ewidencja_pojazdow.Services;

namespace Ewidencja_pojazdow.Pages;

public partial class LogiAudytowePage : ContentPage
{
    public LogiAudytowePage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (!AuthService.Instance.CzyKsiegowa)
        {
            _ = DisplayAlertAsync("Brak dostepu", "Tylko ksiegowa ma dostep do logow.", "OK");
            _ = Shell.Current.GoToAsync("..");
            return;
        }

        OdswiezDane();
    }

    private void OdswiezDane()
    {
        var service = EwidencjaService.Instance;
        ListaLogow.ItemsSource = service.PobierzLogiAudytowe();
    }
}
