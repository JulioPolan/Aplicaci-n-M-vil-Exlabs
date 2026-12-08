using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using Ex_labs.Models;
using Entry = Ex_labs.Models.Entry;

namespace Ex_labs.Views;

public partial class PatientPage : ContentPage
{
    private readonly Supabase.Client _supabase;
    private readonly IServiceProvider? _services;
    private PatientRecord? _currentPatient;
    private readonly ObservableCollection<PatientAppointmentItem> _allAppointments = new();

    public ObservableCollection<PatientAppointmentItem> FilteredAppointments { get; } = new();

    public int AppointmentCount => FilteredAppointments.Count;

    public string SearchText { get; set; } = string.Empty;

    public PatientPage(Supabase.Client supabase, PatientRecord? currentPatient = null)
        : this(supabase, null, currentPatient)
    {
    }

    public PatientPage(Supabase.Client supabase, IServiceProvider? services, PatientRecord? currentPatient = null)
    {
        _supabase = supabase;
        _services = services;
        _currentPatient = currentPatient;
        InitializeComponent();
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadPatientEntriesFromSupabaseAsync();
    }

    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlert(
            "Cerrar sesión",
            "¿Deseas cerrar la sesión actual?",
            "Cerrar sesión",
            "Cancelar");

        if (!confirm)
            return;

        _currentPatient = null;
        _allAppointments.Clear();
        FilteredAppointments.Clear();
        SearchText = string.Empty;
        OnPropertyChanged(nameof(SearchText));
        OnPropertyChanged(nameof(AppointmentCount));

        try
        {
            if (_supabase.Auth.CurrentSession is not null)
            {
                await _supabase.Auth.SignOut();
            }
        }
        catch
        {
            // Continuar con limpieza local aunque no haya sesión Auth activa
        }

        var loginPage = _services?.GetService<LoginPage>() ?? new LoginPage(_supabase, _services!);
        loginPage.ResetLoginState();

        if (Application.Current?.MainPage is NavigationPage navPage)
        {
            await navPage.Navigation.PushAsync(loginPage);
            var existingPages = navPage.Navigation.NavigationStack
                .Where(p => p != loginPage)
                .ToList();

            foreach (var page in existingPages)
            {
                navPage.Navigation.RemovePage(page);
            }
        }
        else if (Application.Current is not null)
        {
            Application.Current.MainPage = new NavigationPage(loginPage);
        }
    }

    private static string NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        string normalized = value.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);

        foreach (char c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }

        return string.Join(" ", sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private HashSet<string> GetPatientNameCandidates()
    {
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (_currentPatient is null)
            return candidates;

        string first = NormalizeText(_currentPatient.FirstName);
        string paternal = NormalizeText(_currentPatient.PaternalLastName);
        string maternal = NormalizeText(_currentPatient.MaternalLastName);

        if (!string.IsNullOrWhiteSpace(first) && !string.IsNullOrWhiteSpace(paternal))
        {
            candidates.Add($"{first} {paternal}");
            candidates.Add($"{paternal} {first}");

            if (!string.IsNullOrWhiteSpace(maternal))
            {
                candidates.Add($"{first} {paternal} {maternal}");
                candidates.Add($"{paternal} {maternal} {first}");
            }
        }
        else if (!string.IsNullOrWhiteSpace(first))
        {
            candidates.Add(first);
        }

        return candidates;
    }

    private bool BelongsToCurrentPatient(Entry entry)
    {
        if (_currentPatient is null)
            return true;

        string entryPatient = NormalizeText(entry.PatientName);
        if (string.IsNullOrWhiteSpace(entryPatient))
            return false;

        var candidates = GetPatientNameCandidates();
        if (candidates.Contains(entryPatient))
            return true;

        string first = NormalizeText(_currentPatient.FirstName);
        string paternal = NormalizeText(_currentPatient.PaternalLastName);

        if (!string.IsNullOrWhiteSpace(first) && !string.IsNullOrWhiteSpace(paternal))
        {
            var tokens = entryPatient.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
            return tokens.Contains(first) && tokens.Contains(paternal);
        }

        return false;
    }

    private async Task LoadPatientEntriesFromSupabaseAsync()
    {
        try
        {
            await _supabase.InitializeAsync();

            var entriesResponse = await _supabase
                .From<Entry>()
                .Order("delivery_at", Supabase.Postgrest.Constants.Ordering.Ascending)
                .Order("created_at", Supabase.Postgrest.Constants.Ordering.Ascending)
                .Get();

            var entries = entriesResponse.Models
                .Where(BelongsToCurrentPatient)
                .ToList();

            _allAppointments.Clear();

            var culture = new CultureInfo("es-ES");

            foreach (var entry in entries)
            {
                string appointmentType = string.IsNullOrWhiteSpace(entry.StudyName)
                    ? (entry.Status ?? "Estudio")
                    : entry.StudyName.Trim();

                DateTimeOffset? displayTime = entry.DeliveryAt ?? entry.CreatedAt;

                string formattedDate = displayTime.HasValue
                    ? displayTime.Value.ToLocalTime().ToString("dd 'de' MMMM", culture)
                    : "Sin fecha";

                string timeShort = displayTime.HasValue
                    ? displayTime.Value.ToLocalTime().ToString("hh:mm", culture)
                    : "--:--";

                string amPm = displayTime.HasValue
                    ? displayTime.Value.ToLocalTime().ToString("tt", culture)
                    : string.Empty;

                string subtitle = !string.IsNullOrWhiteSpace(entry.PatientName)
                    ? entry.PatientName.Trim()
                    : (entry.OrderNumber.HasValue ? $"Orden #{entry.OrderNumber}" : "Sin asignar");

                _allAppointments.Add(new PatientAppointmentItem(
                    id: entry.Id,
                    appointmentType: appointmentType,
                    date: formattedDate,
                    timeShort: timeShort,
                    amPm: amPm,
                    doctorName: subtitle,
                    deliveryMethod: entry.Status ?? "Abierto"));
            }

            FilterAppointments();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudieron cargar tus citas: {ex.Message}", "OK");
        }
    }

    private async void OnNewAppointmentClicked(object sender, EventArgs e)
    {
        var newApptPage = new PatientAppointmentModal(_supabase, _currentPatient);
        await Navigation.PushAsync(newApptPage);
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        SearchText = e.NewTextValue ?? string.Empty;
        FilterAppointments();
    }

    private async void OnAppointmentSelected(object sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not PatientAppointmentItem appointment)
        {
            return;
        }

        string details =
            $"Fecha: {appointment.Date}\n" +
            $"Hora: {appointment.TimeShort} {appointment.AmPm}\n" +
            $"Paciente: {appointment.DoctorName}\n" +
            $"Estado: {appointment.DeliveryMethod}";

        string action = await DisplayActionSheet(
            appointment.AppointmentType,
            "Cerrar",
            "Eliminar cita",
            null,
            details);

        if (action == "Eliminar cita")
        {
            bool confirm = await DisplayAlert(
                "Confirmar eliminación",
                $"¿Deseas eliminar la cita \"{appointment.AppointmentType}\" del {appointment.Date}?",
                "Eliminar",
                "Cancelar");

            if (!confirm)
            {
                return;
            }

            try
            {
                await _supabase.InitializeAsync();
                await _supabase
                    .From<Entry>()
                    .Filter("id", Supabase.Postgrest.Constants.Operator.Equals, appointment.Id.ToString())
                    .Delete();

                await LoadPatientEntriesFromSupabaseAsync();
                await DisplayAlert("Eliminada", "La cita se eliminó de la base de datos.", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"No se pudo eliminar la cita: {ex.Message}", "OK");
            }
        }
    }

    private void FilterAppointments()
    {
        string search = SearchText.Trim();

        IEnumerable<PatientAppointmentItem> results = _allAppointments.Where(item =>
            string.IsNullOrWhiteSpace(search)
            || item.AppointmentType.Contains(search, StringComparison.OrdinalIgnoreCase)
            || item.DoctorName.Contains(search, StringComparison.OrdinalIgnoreCase));

        FilteredAppointments.Clear();
        foreach (PatientAppointmentItem item in results)
        {
            FilteredAppointments.Add(item);
        }

        OnPropertyChanged(nameof(AppointmentCount));
    }
}

public sealed class PatientAppointmentItem
{
    public Guid Id { get; }
    public string AppointmentType { get; }
    public string Date { get; }
    public string TimeShort { get; }
    public string AmPm { get; }
    public string DoctorName { get; }
    public string DeliveryMethod { get; }

    public PatientAppointmentItem(
        Guid id,
        string appointmentType,
        string date,
        string timeShort,
        string amPm,
        string doctorName,
        string deliveryMethod)
    {
        Id = id;
        AppointmentType = appointmentType;
        Date = date;
        TimeShort = timeShort;
        AmPm = amPm;
        DoctorName = doctorName;
        DeliveryMethod = deliveryMethod;
    }
}