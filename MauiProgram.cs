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
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Services
        builder.Services.AddSingleton<DatabaseService>();
        builder.Services.AddSingleton<ICalendarService, CalendarService>();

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
