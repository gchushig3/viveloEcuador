using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace SocioMobileApp;

public partial class LoginPage : ContentPage
{
    readonly Api api;
    readonly TaskCompletionSource<bool> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    bool registering;
    bool busy;
    bool authenticated;

    LoginPage(Api api, bool register)
    {
        InitializeComponent();
        this.api = api;
        SetMode(register);
    }

    public static async Task<bool> Ensure(Page caller, Api api, bool register = false)
    {
        if (await api.Current() is not null) return true;
        var page = new LoginPage(api, register);
        await caller.Navigation.PushModalAsync(page);
        return await page.completion.Task;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        completion.TrySetResult(authenticated);
    }

    protected override bool OnBackButtonPressed() => busy || base.OnBackButtonPressed();

    void SetMode(bool register)
    {
        registering = register;
        Names.IsVisible = PasswordHint.IsVisible = register;
        Title = Heading.Text = register ? "Crear cuenta" : "Iniciar sesión";
        SubmitButton.Text = register ? "Crear mi cuenta" : "Ingresar";
        SwitchButton.Text = register ? "Ya tengo una cuenta" : "Crear una cuenta";
        Error.Text = Password.Text = "";
    }

    void SwitchMode(object? sender, EventArgs e) => SetMode(!registering);

    async void Submit(object? sender, EventArgs e)
    {
        if (busy) return;
        busy = true;
        Form.IsEnabled = false;
        Error.Text = "";
        var created = false;
        var email = Email.Text?.Trim().ToLowerInvariant() ?? "";
        var password = Password.Text ?? "";
        try
        {
            if (registering)
            {
                var first = FirstName.Text?.Trim() ?? "";
                var last = LastName.Text?.Trim() ?? "";
                if (first.EnumerateRunes().Count() is < 1 or > 120 || last.EnumerateRunes().Count() is < 1 or > 120)
                    throw new ArgumentException("Escribe tu nombre y apellido, de hasta 120 caracteres cada uno.");
                if (email.Length > 160 || !Regex.IsMatch(email, @"\A[a-z0-9._%+\-]+@[a-z0-9.\-]+\.[a-z]{2,}\z"))
                    throw new ArgumentException("Escribe un correo electrónico válido.");
                if (password.EnumerateRunes().Count() < 12 || Encoding.UTF8.GetByteCount(password) > 72 || password.Contains('\0'))
                    throw new ArgumentException("La contraseña debe tener al menos 12 caracteres y ocupar como máximo 72 bytes.");
                await api.Register(first, last, email, password);
                created = true;
                SetMode(false);
                Email.Text = email;
            }
            await api.Login(email, password);
            Password.Text = "";
            if (created) await DisplayAlertAsync("Cuenta creada", "Ya puedes usar tu cuenta en Vívelo Ecuador.", "Continuar");
            authenticated = true;
            await Navigation.PopModalAsync();
        }
        catch (ApiError ex) when (registering && ex.Status == HttpStatusCode.Conflict)
        {
            Error.Text = "Ese correo ya tiene una cuenta. Pulsa «Ya tengo una cuenta» para ingresar.";
        }
        catch (Exception ex)
        {
            Error.Text = created ? $"Tu cuenta ya está creada. Inicia sesión para continuar. {ex.Message}" : ex.Message;
        }
        finally
        {
            busy = false;
            Form.IsEnabled = true;
        }
    }

    async void Back(object? sender, EventArgs e)
    {
        if (!busy) await Navigation.PopModalAsync();
    }
}
