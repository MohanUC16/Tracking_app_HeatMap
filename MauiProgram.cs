using LocationHeatmap.Services;
using Microsoft.Extensions.Logging;

namespace LocationHeatmap;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiMaps();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        var databasePath = Path.Combine(FileSystem.AppDataDirectory, "location-history.db3");
        builder.Services.AddSingleton(new LocationDatabase(databasePath));
        builder.Services.AddSingleton<LocationTrackingService>();
        builder.Services.AddSingleton<MainPage>();

        return builder.Build();
    }
}
