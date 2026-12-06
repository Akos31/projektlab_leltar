using InventoryApp.Client.Services;
using Microsoft.Extensions.Logging;
using Plugin.Maui.Audio;

namespace InventoryApp.Client;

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

        builder.Services.AddSingleton<UserSession>();
        builder.Services.AddSingleton(sp =>
            new HttpClient(new SessionExpiryHandler(sp.GetRequiredService<UserSession>()))
            {
                BaseAddress = new Uri(DeviceInfo.Platform == DevicePlatform.Android
                    ? "https://10.0.2.2:7080/" : "https://localhost:7080/")
            });
        builder.Services.AddSingleton<ApiService>();
        builder.Services.AddSingleton<RealtimeService>();
        builder.Services.AddSingleton(AudioManager.Current);
        builder.Services.AddSingleton<SoundService>();
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<ScanPage>();
        builder.Services.AddTransient<ScansPage>();
        builder.Services.AddTransient<AssetsPage>();
        builder.Services.AddTransient<ImportPage>();
        builder.Services.AddTransient<ZonesPage>();
        builder.Services.AddTransient<AssetTypesPage>();
        builder.Services.AddTransient<UsersPage>();
        builder.Services.AddTransient<ComparePage>();
        builder.Services.AddTransient<ResultPage>();
        builder.Services.AddTransient<ProfilePage>();

#if WINDOWS
        Microsoft.Maui.Handlers.SwitchHandler.Mapper.AppendToMapping("CompactSwitch", (handler, view) =>
        {
            handler.PlatformView.MinWidth = 0;
            handler.PlatformView.OnContent = null;
            handler.PlatformView.OffContent = null;
        });
#endif

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}