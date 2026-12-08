using Ex_labs.Views;
using Microsoft.Extensions.Logging;
using Supabase;

namespace Ex_labs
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

#if DEBUG
            builder.Logging.AddDebug();
#endif

            var supabaseUrl = "https://ajvcwlvpxqmutedbebbm.supabase.co";
            var supabaseKey = "sb_publishable_R6ACRPTlvie5-KrQ4U4ufw_qUyNUhYd";

            var options = new SupabaseOptions
            {
                AutoRefreshToken = true,
                AutoConnectRealtime = true
            };

            builder.Services.AddSingleton(_ => new Client(supabaseUrl, supabaseKey, options));

            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<DoctorsPage>();
            builder.Services.AddTransient<Appointments_Doctor>();
            builder.Services.AddTransient<PatientPage>();

            return builder.Build();
        }
    }
}