using System.Collections.ObjectModel;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Ex_labs.Views;

public partial class PatientPage : ContentPage
{
    private readonly Supabase.Client _supabase;
    private readonly ObservableCollection<PatientAppointmentItem> _allAppointments = new();

    public ObservableCollection<PatientAppointmentItem> FilteredAppointments { get; } = new();

    public int AppointmentCount => FilteredAppointments.Count;

    public string SearchText { get; set; } = string.Empty;

    public PatientPage(Supabase.Client supabase)
    {
        _supabase = supabase;
        InitializeComponent();
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadPatientAppointmentsFromSupabaseAsync();
    }

    private async Task LoadPatientAppointmentsFromSupabaseAsync()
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

            var doctorIds = appointments
                .Where(a => a.DoctorId.HasValue)
                .Select(a => a.DoctorId!.Value)
                .Distinct()
                .ToList();

            Dictionary<Guid, string> doctorNames = new();

            if (doctorIds.Count > 0)
            {
                var doctorsResponse = await _supabase
                    .From<DoctorSummary>()
                    .Filter("id", Supabase.Postgrest.Constants.Operator.In, doctorIds)
                    .Get();

                doctorNames = doctorsResponse.Models
                    .ToDictionary(d => d.Id, d => d.FullName ?? "Médico asignado");
            }

            _allAppointments.Clear();

            var culture = new System.Globalization.CultureInfo("es-ES");

            foreach (var appt in appointments)
            {
                string appointmentType = string.IsNullOrWhiteSpace(appt.Reason)
                    ? (appt.Status ?? "Consulta")
                    : appt.Reason;

                string formattedDate = appt.AppointmentDate.HasValue
                    ? appt.AppointmentDate.Value.ToString("dd 'de' MMMM", culture)
                    : "Sin fecha";

                string timeShort = appt.StartTime.HasValue
                    ? appt.StartTime.Value.ToString("hh:mm", culture)
                    : "--:--";

                string amPm = appt.StartTime.HasValue
                    ? appt.StartTime.Value.ToString("tt", culture)
                    : string.Empty;

                string doctorName = appt.DoctorId.HasValue && doctorNames.TryGetValue(appt.DoctorId.Value, out var name)
                    ? name
                    : "Sin asignar";

                _allAppointments.Add(new PatientAppointmentItem(
                    appointmentType: appointmentType,
                    date: formattedDate,
                    timeShort: timeShort,
                    amPm: amPm,
                    doctorName: doctorName,
                    deliveryMethod: appt.Status ?? "Pendiente"));
            }

            FilterAppointments();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudieron cargar tus citas: {ex.Message}", "OK");
        }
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

        await DisplayAlert(
            appointment.AppointmentType,
            $"Fecha: {appointment.Date}\nHora: {appointment.TimeShort} {appointment.AmPm}\nMédico: {appointment.DoctorName}\nEstado: {appointment.DeliveryMethod}",
            "Entendido");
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

[Table("users")]
public sealed class DoctorSummary : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; }

    [Column("full_name")]
    public string? FullName { get; set; }
}

public sealed class PatientAppointmentItem
{
    public string AppointmentType { get; }
    public string Date { get; }
    public string TimeShort { get; }
    public string AmPm { get; }
    public string DoctorName { get; }
    public string DeliveryMethod { get; }

    public PatientAppointmentItem(
        string appointmentType,
        string date,
        string timeShort,
        string amPm,
        string doctorName,
        string deliveryMethod)
    {
        AppointmentType = appointmentType;
        Date = date;
        TimeShort = timeShort;
        AmPm = amPm;
        DoctorName = doctorName;
        DeliveryMethod = deliveryMethod;
    }
}