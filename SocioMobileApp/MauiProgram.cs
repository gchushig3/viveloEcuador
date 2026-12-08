namespace SocioMobileApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder=MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.Services.AddSingleton<Api>();
        builder.Services.AddSingleton<BookingFlow>();
        builder.Services.AddSingleton<CatalogModel>();
        builder.Services.AddSingleton<MainPage>();
        builder.Services.AddTransient<DetailModel>();
        builder.Services.AddTransient<HistoryModel>();
        builder.Services.AddTransient<VoucherModel>();
        builder.Services.AddTransient<CheckoutModel>();
        builder.Services.AddTransient<DetailPage>();
        builder.Services.AddTransient<HistoryPage>();
        builder.Services.AddTransient<VoucherPage>();
        builder.Services.AddTransient<CheckoutPage>();
        return builder.Build();
    }
}

