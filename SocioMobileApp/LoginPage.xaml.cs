namespace SocioMobileApp;
public partial class LoginPage : ContentPage
{
    readonly Api api;
    bool busy;
    readonly TaskCompletionSource<bool> completion = new();
    LoginPage(Api api) { InitializeComponent(); this.api=api; }
    public static async Task<bool> Ensure(Page caller, Api api)
    {
        if (await api.Current() is not null) return true;
        var page=new LoginPage(api);
        await caller.Navigation.PushModalAsync(page);
        return await page.completion.Task;
    }
    bool authenticated;
    protected override void OnDisappearing() { base.OnDisappearing(); completion.TrySetResult(authenticated); }
    async void Login(object? sender,EventArgs e)
    {
        if (busy) return;
        busy=true;
        try
        {
            await api.Login(Email.Text?.Trim() ?? "",Password.Text ?? "");
            Password.Text="";
            authenticated=true;
            await Navigation.PopModalAsync();
        }
        catch(Exception ex) { Error.Text=ex.Message; }
        finally { busy=false; }
    }
    async void Back(object? sender,EventArgs e) { if(!busy) await Navigation.PopModalAsync(); }
}
