using Ewidencja_pojazdow.Pages;

namespace Ewidencja_pojazdow;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
		Routing.RegisterRoute(nameof(LoginPage), typeof(LoginPage));
		Routing.RegisterRoute(nameof(DashboardPage), typeof(DashboardPage));
		Routing.RegisterRoute(nameof(DodajWpisPage), typeof(DodajWpisPage));
		Routing.RegisterRoute(nameof(TankowanieListaPage), typeof(TankowanieListaPage));
		Routing.RegisterRoute(nameof(TankowanieFormPage), typeof(TankowanieFormPage));
		Routing.RegisterRoute(nameof(LogiAudytowePage), typeof(LogiAudytowePage));
		Routing.RegisterRoute(nameof(StatystykiPage), typeof(StatystykiPage));
		Routing.RegisterRoute(nameof(ProfilPracownikaPage), typeof(ProfilPracownikaPage));
		Routing.RegisterRoute(nameof(PlanowanieTrasPage), typeof(PlanowanieTrasPage));
		Routing.RegisterRoute(nameof(PlanowaneTrasyPage), typeof(PlanowaneTrasyPage));
		Routing.RegisterRoute(nameof(DodajPojazdPage), typeof(DodajPojazdPage));
	}
}
