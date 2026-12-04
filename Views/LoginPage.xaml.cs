using Ex_labs.Models;
using Supabase;

namespace Ex_labs.Views;

public partial class LoginPage : ContentPage
{
    private readonly Client _supabase;
    private readonly IServiceProvider _services;
    private string _selectedRole = "Patient";

    public LoginPage(Client supabase, IServiceProvider services)
    {
        _supabase = supabase;
        _services = services;
        InitializeComponent();
        UpdateRoleVisualState();
    }

    private void OnSelectPatientClicked(object sender, EventArgs e)
    {
        _selectedRole = "Patient";
        UpdateRoleVisualState();
    }

    private void OnSelectWorkerClicked(object sender, EventArgs e)
    {
        _selectedRole = "Worker";
        UpdateRoleVisualState();
    }

    private void UpdateRoleVisualState()
    {
        bool isPatient = _selectedRole == "Patient";

        BtnRolePatient.BackgroundColor = isPatient ? Color.FromArgb("#008FB8") : Color.FromArgb("#E6F2F7");
        BtnRolePatient.TextColor = isPatient ? Colors.White : Color.FromArgb("#006B8F");

        BtnRoleWorker.BackgroundColor = !isPatient ? Color.FromArgb("#008FB8") : Color.FromArgb("#E6F2F7");
        BtnRoleWorker.TextColor = !isPatient ? Colors.White : Color.FromArgb("#006B8F");
    }

    private void OnTogglePasswordClicked(object sender, EventArgs e)
    {
        PasswordEntry.IsPassword = !PasswordEntry.IsPassword;
        BtnTogglePassword.Text = PasswordEntry.IsPassword ? "Ver" : "Ocultar";
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;

        string identifier = EmailEntry.Text?.Trim() ?? string.Empty;
        string password = PasswordEntry.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(password))
        {
            ShowError("Por favor ingresa tu correo/usuario y contraseña.");
            return;
        }

        SetLoading(true);

        try
        {
            await _supabase.InitializeAsync();

            if (_selectedRole == "Worker")
            {
                var response = await _supabase
                    .From<UserRecord>()
                    .Get();

                string idLower = identifier.ToLowerInvariant();
                var doctor = response.Models.FirstOrDefault(u =>
                    string.Equals(u.Role, "medico", StringComparison.OrdinalIgnoreCase) &&
                    u.IsActive == true &&
                    (
                        (!string.IsNullOrWhiteSpace(u.Email) && u.Email.ToLowerInvariant() == idLower) ||
                        (!string.IsNullOrWhiteSpace(u.Username) && u.Username.ToLowerInvariant() == idLower)
                    ));

                if (doctor is null || string.IsNullOrEmpty(doctor.PasswordHash) || doctor.PasswordHash != password)
                {
                    ShowError("Credenciales inválidas o usuario sin rol de médico activo.");
                    return;
                }

                await DisplayAlert("Acceso Médico", $"Bienvenido Dr./Dra. {doctor.FullName}", "Continuar");
                var doctorsPage = _services.GetService<DoctorsPage>() ?? new DoctorsPage(_supabase, _services);
                await Navigation.PushAsync(doctorsPage);
            }
            else
            {
                var patientResponse = await _supabase
                    .From<PatientRecord>()
                    .Get();

                string idLower = identifier.ToLowerInvariant();
                var patient = patientResponse.Models.FirstOrDefault(p =>
                    !string.IsNullOrWhiteSpace(p.Email) &&
                    p.Email.ToLowerInvariant() == idLower);

                if (patient is null || string.IsNullOrEmpty(patient.PasswordHash) || patient.PasswordHash != password)
                {
                    ShowError("Correo o contraseña de paciente incorrectos.");
                    return;
                }

                await DisplayAlert("Acceso Paciente", $"Bienvenido {patient.FirstName} {patient.PaternalLastName}", "Continuar");
                var patientPage = _services.GetService<PatientPage>() ?? new PatientPage(_supabase);
                await Navigation.PushAsync(patientPage);
            }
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
        BtnRolePatient.IsEnabled = !isLoading;
        BtnRoleWorker.IsEnabled = !isLoading;
    }
}