using Erinnerfant.Data;
using Erinnerfant.Services;
using Erinnerfant.ViewModels;
using Erinnerfant.Views;

namespace Erinnerfant;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        // Services
        builder.Services.AddSingleton<IDatabaseService, DatabaseService>();
        builder.Services.AddSingleton<ICalendarService, SampleCalendarService>();
        builder.Services.AddSingleton<INavigationService, ShellNavigationService>();

        // ViewModels
        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<LogEventViewModel>();
        builder.Services.AddTransient<RecallViewModel>();
        builder.Services.AddTransient<AppointmentViewModel>();
        builder.Services.AddTransient<SetupViewModel>();

        // Pages
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<LogEventPage>();
        builder.Services.AddTransient<RecallPage>();
        builder.Services.AddTransient<AppointmentPage>();
        builder.Services.AddTransient<SetupPage>();

        return builder.Build();
    }
}
