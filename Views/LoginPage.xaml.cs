using Ex_labs.Models;
using Supabase;

namespace Ex_labs.Views;

public partial class LoginPage : ContentPage
{
    private readonly Client _supabase;
    private readonly IServiceProvider _services;
    private bool _isSupabaseInitialized;

    public LoginPage(Client supabase, IServiceProvider services)
    {
        _supabase = supabase;
        _services = services;
        InitializeComponent();
    }

    public void ResetLoginState()
    {
        EmailEntry.Text = string.Empty;
        PasswordEntry.Text = string.Empty;
        PasswordEntry.IsPassword = true;
        BtnTogglePassword.Text = "Ver";
        ErrorLabel.Text = string.Empty;
        ErrorLabel.IsVisible = false;
        SetLoading(false);
    }

    private void OnTogglePasswordClicked(object sender, EventArgs e)
    {
        PasswordEntry.IsPassword = !PasswordEntry.IsPassword;
        BtnTogglePassword.Text = PasswordEntry.IsPassword ? "Ver" : "Ocultar";
    }

    private async Task EnsureSupabaseInitializedAsync()
    {
        if (_isSupabaseInitialized)
            return;

        try
        {
            await _supabase.InitializeAsync();
            _isSupabaseInitialized = true;
        }
        catch (NotImplementedException)
        {
            // En algunas configuraciones de Supabase cliente en MAUI, algún submódulo opcional
            // lanza NotImplementedException en InitializeAsync aunque Postgrest funcione.
            _isSupabaseInitialized = true;
        }
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;

        string identifier = EmailEntry.Text?.Trim() ?? string.Empty;
        string password = PasswordEntry.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(password))
        {
            ShowError("Por favor ingresa tu correo o usuario y contraseña.");
            return;
        }

        SetLoading(true);

        try
        {
            await EnsureSupabaseInitializedAsync();
            string idLower = identifier.ToLowerInvariant();

            // 1. Buscar si corresponde a un médico activo
            var usersResponse = await _supabase
                .From<UserRecord>()
                .Get();

            var doctor = usersResponse.Models.FirstOrDefault(u =>
                string.Equals(u.Role, "medico", StringComparison.OrdinalIgnoreCase) &&
                u.IsActive == true &&
                (
                    (!string.IsNullOrWhiteSpace(u.Email) && u.Email.ToLowerInvariant() == idLower) ||
                    (!string.IsNullOrWhiteSpace(u.Username) && u.Username.ToLowerInvariant() == idLower)
                ));

            if (doctor is not null)
            {
                if (string.IsNullOrEmpty(doctor.PasswordHash) || doctor.PasswordHash != password)
                {
                    ShowError("Contraseña incorrecta.");
                    return;
                }

                await DisplayAlert("Acceso Médico", $"Bienvenido Dr./Dra. {doctor.FullName}", "Continuar");
                var doctorsPage = new DoctorsPage(_supabase, _services, doctor);
                await Navigation.PushAsync(doctorsPage);
                return;
            }

            // 2. Si no es médico, buscar en pacientes
            var patientResponse = await _supabase
                .From<PatientRecord>()
                .Get();

            var patient = patientResponse.Models.FirstOrDefault(p =>
                !string.IsNullOrWhiteSpace(p.Email) &&
                p.Email.ToLowerInvariant() == idLower);

            if (patient is not null)
            {
                if (string.IsNullOrEmpty(patient.PasswordHash) || patient.PasswordHash != password)
                {
                    ShowError("Contraseña incorrecta.");
                    return;
                }

                string displayName = $"{patient.FirstName} {patient.PaternalLastName}".Trim();
                await DisplayAlert("Acceso Paciente", $"Bienvenido {displayName}", "Continuar");
                var patientPage = new PatientPage(_supabase, _services, patient);
                await Navigation.PushAsync(patientPage);
                return;
            }

            ShowError("No se encontró ninguna cuenta con ese correo o usuario.");
        }
        catch (Exception ex)
        {
            ShowError($"No se pudo iniciar sesión: {ex.Message}");
        }
        finally
        {
            SetLoading(false);
        }
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }

    private void SetLoading(bool isLoading)
    {
        LoadingIndicator.IsVisible = isLoading;
        LoadingIndicator.IsRunning = isLoading;
        BtnLogin.IsEnabled = !isLoading;
        BtnTogglePassword.IsEnabled = !isLoading;
    }
}