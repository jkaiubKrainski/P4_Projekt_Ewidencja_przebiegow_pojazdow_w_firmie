using Ewidencja_pojazdow.Services;

namespace Ewidencja_pojazdow.Pages;

public partial class PlanowaneTrasyPage : ContentPage
{
    public PlanowaneTrasyPage()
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

        ListaPlanowanychTras.ItemsSource = EwidencjaService.Instance.PobierzPlanowaneTrasyDlaUzytkownika(user);
    }
}
