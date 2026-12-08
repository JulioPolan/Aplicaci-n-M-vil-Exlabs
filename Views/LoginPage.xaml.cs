using System.Text.Json;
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

    private static JsonElement? ExtractFirstRpcRow(object? rawContent)
    {
        if (rawContent is null)
            return null;

        string json = rawContent is string s ? s : JsonSerializer.Serialize(rawContent);
        if (string.IsNullOrWhiteSpace(json))
            return null;

        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;

        if (root.ValueKind == JsonValueKind.Array)
        {
            if (root.GetArrayLength() == 0)
                return null;

            return root[0].Clone();
        }

        if (root.ValueKind == JsonValueKind.Object)
        {
            return root.Clone();
        }

        return null;
    }

    private static string? GetJsonString(JsonElement el, string propName)
    {
        if (!el.TryGetProperty(propName, out JsonElement prop) || prop.ValueKind == JsonValueKind.Null)
            return null;

        return prop.ValueKind == JsonValueKind.String ? prop.GetString() : prop.ToString();
    }

    private static Guid GetJsonGuid(JsonElement el, string propName)
    {
        string? val = GetJsonString(el, propName);
        return Guid.TryParse(val, out Guid guid) ? guid : Guid.Empty;
    }

    private static Guid? GetJsonNullableGuid(JsonElement el, string propName)
    {
        string? val = GetJsonString(el, propName);
        return Guid.TryParse(val, out Guid guid) ? guid : null;
    }

    private static bool? GetJsonNullableBool(JsonElement el, string propName)
    {
        if (!el.TryGetProperty(propName, out JsonElement prop) || prop.ValueKind == JsonValueKind.Null)
            return null;

        if (prop.ValueKind == JsonValueKind.True) return true;
        if (prop.ValueKind == JsonValueKind.False) return false;

        return bool.TryParse(prop.ToString(), out bool b) ? b : null;
    }

    private static int GetJsonInt(JsonElement el, string propName)
    {
        if (!el.TryGetProperty(propName, out JsonElement prop) || prop.ValueKind == JsonValueKind.Null)
            return 0;

        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out int num))
            return num;

        return int.TryParse(prop.ToString(), out int parsed) ? parsed : 0;
    }

    private static DateTime? GetJsonNullableDateTime(JsonElement el, string propName)
    {
        string? val = GetJsonString(el, propName);
        if (string.IsNullOrWhiteSpace(val))
            return null;

        return DateTime.TryParse(val, out DateTime dt) ? dt : null;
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

            var rpcParams = new Dictionary<string, object>
            {
                { "p_identifier", identifier },
                { "p_plain_password", password }
            };

            // 1. Validar si corresponde a un usuario / médico activo vía RPC (bcrypt en servidor)
            var userRpcResponse = await _supabase.Rpc("verify_user_login", rpcParams);
            JsonElement? userRow = ExtractFirstRpcRow(userRpcResponse?.Content);

            if (userRow is JsonElement uEl)
            {
                bool isActive = GetJsonNullableBool(uEl, "is_active") ?? true;
                string role = GetJsonString(uEl, "role") ?? string.Empty;

                if (!isActive)
                {
                    ShowError("Tu cuenta está inactiva.");
                    return;
                }

                if (!string.Equals(role, "medico", StringComparison.OrdinalIgnoreCase))
                {
                    ShowError("Este acceso móvil es exclusivo para médicos y pacientes.");
                    return;
                }

                var doctor = new UserRecord
                {
                    Id = GetJsonGuid(uEl, "id"),
                    FullName = GetJsonString(uEl, "full_name"),
                    Username = GetJsonString(uEl, "username"),
                    Email = GetJsonString(uEl, "email"),
                    Role = role,
                    Phone = GetJsonString(uEl, "phone"),
                    IsActive = isActive
                };

                await DisplayAlert("Acceso Médico", $"Bienvenido Dr./Dra. {doctor.FullName}", "Continuar");
                var doctorsPage = new DoctorsPage(_supabase, _services, doctor);
                await Navigation.PushAsync(doctorsPage);
                return;
            }

            // 2. Si no es médico, validar si corresponde a un paciente vía RPC (bcrypt en servidor)
            var patientRpcResponse = await _supabase.Rpc("verify_patient_login", rpcParams);
            JsonElement? patientRow = ExtractFirstRpcRow(patientRpcResponse?.Content);

            if (patientRow is JsonElement pEl)
            {
                var patient = new PatientRecord
                {
                    Id = GetJsonGuid(pEl, "id"),
                    PatientCode = GetJsonInt(pEl, "patient_code"),
                    PaternalLastName = GetJsonString(pEl, "paternal_last_name"),
                    MaternalLastName = GetJsonString(pEl, "maternal_last_name"),
                    FirstName = GetJsonString(pEl, "first_name"),
                    BirthDate = GetJsonNullableDateTime(pEl, "birth_date"),
                    Gender = GetJsonString(pEl, "gender"),
                    Email = GetJsonString(pEl, "email"),
                    AssignedDoctorId = GetJsonNullableGuid(pEl, "assigned_doctor_id")
                };

                string displayName = $"{patient.FirstName} {patient.PaternalLastName}".Trim();
                await DisplayAlert("Acceso Paciente", $"Bienvenido {displayName}", "Continuar");
                var patientPage = new PatientPage(_supabase, _services, patient);
                await Navigation.PushAsync(patientPage);
                return;
            }

            ShowError("Credenciales incorrectas o cuenta no encontrada.");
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