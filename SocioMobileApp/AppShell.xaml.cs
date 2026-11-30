namespace SocioMobileApp;

public partial class AppShell : Shell
{
    public AppShell(MainPage catalog)
    {
        InitializeComponent();
        Catalog.Content=catalog;
        Routing.RegisterRoute("detalle",typeof(DetailPage));
        Routing.RegisterRoute("reservas",typeof(HistoryPage));
        Routing.RegisterRoute("voucher",typeof(VoucherPage));
    }
}
