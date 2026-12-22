using Microsoft.Extensions.Logging;

namespace AI_Assistente
{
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

            builder.Services.AddSingleton(sp =>
            {
                var baseUrl = DeviceInfo.Platform == DevicePlatform.Android
                    ? "http://10.0.2.2:3002/"
                    : "http://localhost:5140/";

                return new HttpClient
                {
                    BaseAddress = new Uri(baseUrl)
                };
            });

            builder.Services.AddTransient<MainPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
