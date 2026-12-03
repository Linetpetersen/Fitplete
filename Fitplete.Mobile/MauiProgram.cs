using Microsoft.Extensions.Logging;

using System.Net.Security;
using Fitplete.Mobile.Services;
using Microsoft.AspNetCore.Components.Authorization;

namespace Fitplete.Mobile;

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
            });

        builder.Services.AddMauiBlazorWebView();

        builder.Services.AddAuthorizationCore();
        builder.Services.AddSingleton<ISecureStorage>(SecureStorage.Default);
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<AppActivityService>();
        builder.Services.AddSingleton<AccountApiService>();
        builder.Services.AddSingleton<FoodApiService>();
        builder.Services.AddSingleton<ExerciseApiService>();
        builder.Services.AddSingleton<WorkoutTemplateApiService>();
        builder.Services.AddSingleton<WorkoutSessionApiService>();
        builder.Services.AddSingleton<RecipeApiService>();
        builder.Services.AddSingleton<MealApiService>();
        builder.Services.AddSingleton<MealCatalogApiService>();
        builder.Services.AddSingleton<NutritionGoalApiService>();
        builder.Services.AddSingleton<CycleApiService>();
        builder.Services.AddSingleton<NutritionCalendarDataService>();
        builder.Services.AddSingleton<ICalendarDataService, FitpleteCalendarDataService>();
        builder.Services.AddSingleton<MobileAuthenticationStateProvider>();
        builder.Services.AddSingleton<AuthenticationStateProvider>(provider =>
            provider.GetRequiredService<MobileAuthenticationStateProvider>());

        builder.Services.AddSingleton<HttpClient>(provider =>
        {
#if DEBUG
            string baseAddress = DeviceInfo.Platform == DevicePlatform.Android
                ? "https://10.0.2.2:7095/"
                : "https://localhost:7095/";

            var handler = new HttpClientHandler();
            if (DeviceInfo.Platform == DevicePlatform.Android)
            {
                handler.ServerCertificateCustomValidationCallback =
                    (request, certificate, chain, errors) =>
                    {
                        bool isLocalApi = request.RequestUri is
                        {
                            Scheme: "https",
                            Host: "10.0.2.2",
                            Port: 7095
                        };

                        return isLocalApi && certificate?.Subject == "CN=localhost"
                            || errors == SslPolicyErrors.None;
                    };
            }

            return new HttpClient(handler)
            {
                BaseAddress = new Uri(baseAddress),
                Timeout = TimeSpan.FromSeconds(20)
            };
#else
            throw new InvalidOperationException(
                "Configure a production HTTPS API address before publishing Fitplete.");
#endif
        });

#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
