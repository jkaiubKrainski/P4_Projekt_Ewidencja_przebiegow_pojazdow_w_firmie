using Microsoft.Extensions.Logging;
using Ewidencja_pojazdow.Pages;

namespace Ewidencja_pojazdow;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

		builder.Services.AddTransient<LoginPage>();
		builder.Services.AddTransient<DashboardPage>();
		builder.Services.AddTransient<DodajWpisPage>();
		builder.Services.AddTransient<TankowanieListaPage>();
		builder.Services.AddTransient<TankowanieFormPage>();
		builder.Services.AddTransient<StatystykiPage>();
		builder.Services.AddTransient<ProfilPracownikaPage>();
		builder.Services.AddTransient<LogiAudytowePage>();
		builder.Services.AddTransient<PlanowanieTrasPage>();
		builder.Services.AddTransient<PlanowaneTrasyPage>();
		builder.Services.AddTransient<DodajPojazdPage>();

		return builder.Build();
	}
}
