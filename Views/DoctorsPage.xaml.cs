using System.Collections.ObjectModel;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Ex_labs.Views;

public partial class DoctorsPage : ContentPage
{
    private readonly Supabase.Client _supabase;
    private readonly IServiceProvider _services;
    private readonly ObservableCollection<AppointmentItem> _allAppointments = new();

    public ObservableCollection<AppointmentItem> FilteredAppointments { get; } = new();

    public int AppointmentCount => FilteredAppointments.Count;

    public string SearchText { get; set; } = string.Empty;

    public DoctorsPage(Supabase.Client supabase, IServiceProvider services)
    {
        _supabase = supabase;
        _services = services;
        InitializeComponent();
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAppointmentsFromSupabaseAsync();
    }

    private async Task LoadAppointmentsFromSupabaseAsync()
    {
        try
        {
            await _supabase.InitializeAsync();

            var appointmentsResponse = await _supabase
                .From<Appointment>()
                .Order("appointment_date", Supabase.Postgrest.Constants.Ordering.Ascending)
                .Order("start_time", Supabase.Postgrest.Constants.Ordering.Ascending)
                .Get();

            var appointments = appointmentsResponse.Models;

            var patientIds = appointments
                .Where(a => a.PatientId.HasValue)
                .Select(a => a.PatientId!.Value)
                .Distinct()
                .ToList();

            Dictionary<Guid, string> patientNames = new();

            if (patientIds.Count > 0)
            {
                var patientsResponse = await _supabase
                    .From<PatientSummary>()
                    .Filter("id", Supabase.Postgrest.Constants.Operator.In, patientIds)
                    .Get();

                patientNames = patientsResponse.Models
                    .ToDictionary(p => p.Id, p => p.FullName ?? "Paciente sin nombre");
            }

            _allAppointments.Clear();

            foreach (var appt in appointments)
            {
                string patientName = appt.PatientId.HasValue && patientNames.TryGetValue(appt.PatientId.Value, out var name)
                    ? name
                    : $"Cita #{appt.AppointmentCode}";

                string appointmentType = string.IsNullOrWhiteSpace(appt.Reason)
                    ? (appt.Status ?? "Consulta")
                    : appt.Reason;

                string formattedDate = appt.AppointmentDate.HasValue
                    ? appt.AppointmentDate.Value.ToString("dd 'de' MMMM", new System.Globalization.CultureInfo("es-ES"))
                    : "Sin fecha";

                string formattedTime = appt.StartTime.HasValue
                    ? appt.StartTime.Value.ToString("hh:mm tt", new System.Globalization.CultureInfo("es-ES"))
                    : "Sin hora";

                _allAppointments.Add(new AppointmentItem(patientName, appointmentType, formattedDate, formattedTime));
            }

            FilterAppointments();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudieron cargar las citas: {ex.Message}", "OK");
        }
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        SearchText = e.NewTextValue ?? string.Empty;
        FilterAppointments();
    }

    private async void OnFilterClicked(object sender, EventArgs e)
    {
        string? selectedType = await DisplayActionSheet(
            "Filtrar por tipo de cita",
            "Cancelar",
            null,
            "Todas",
            "Consulta de seguimiento",
            "Resultados de laboratorio",
            "Consulta general",
            "Control de tratamiento",
            "Primera consulta");

        if (selectedType is null or "Cancelar")
        {
            return;
        }

        FilterAppointments(selectedType == "Todas" ? null : selectedType);
    }

    private async void OnAppointmentSelected(object sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not AppointmentItem appointment)
        {
            return;
        }

        await DisplayAlert(
            appointment.PatientName,
            $"{appointment.AppointmentType}\n{appointment.Date}\n{appointment.Time}",
            "Entendido");
    }

    private void FilterAppointments(string? appointmentType = null)
    {
        string search = SearchText.Trim();

        IEnumerable<AppointmentItem> results = _allAppointments.Where(appointment =>
            (string.IsNullOrWhiteSpace(search)
             || appointment.PatientName.Contains(search, StringComparison.OrdinalIgnoreCase)
             || appointment.AppointmentType.Contains(search, StringComparison.OrdinalIgnoreCase))
            && (appointmentType is null || appointment.AppointmentType.Equals(appointmentType, StringComparison.OrdinalIgnoreCase)));

        FilteredAppointments.Clear();
        foreach (AppointmentItem appointment in results)
        {
            FilteredAppointments.Add(appointment);
        }

        OnPropertyChanged(nameof(AppointmentCount));
    }

    private async void OnCreateEntryClicked(object sender, EventArgs e)
    {
        var modalPage = _services.GetService<Appointments_Doctor>() ?? new Appointments_Doctor(_supabase, _services);
        await Navigation.PushAsync(modalPage);
    }
}

[Table("patients")]
public sealed class PatientSummary : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; }

    [Column("full_name")]
    public string? FullName { get; set; }
}

public sealed class AppointmentItem
{
    public string PatientName { get; }
    public string AppointmentType { get; }
    public string Date { get; }
    public string Time { get; }
    public string Initials { get; }

    public AppointmentItem(string patientName, string appointmentType, string date, string time)
    {
        PatientName = patientName;
        AppointmentType = appointmentType;
        Date = date;
        Time = time;
        Initials = string.Concat(patientName
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(word => word[0]))
            .ToUpperInvariant();
    }
}