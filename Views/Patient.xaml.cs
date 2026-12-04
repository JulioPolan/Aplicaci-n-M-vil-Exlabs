using System.Collections.ObjectModel;
using Ex_labs.Models;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using Entry = Ex_labs.Models.Entry;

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
        await LoadPatientEntriesFromSupabaseAsync();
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

            var entries = entriesResponse.Models;

            var registeredByIds = entries
                .Where(e => e.RegisteredBy.HasValue)
                .Select(e => e.RegisteredBy!.Value)
                .Distinct()
                .ToList();

            Dictionary<Guid, string> userNames = new();

            if (registeredByIds.Count > 0)
            {
                var usersResponse = await _supabase
                    .From<DoctorSummary>()
                    .Filter("id", Supabase.Postgrest.Constants.Operator.In, registeredByIds)
                    .Get();

                userNames = usersResponse.Models
                    .ToDictionary(u => u.Id, u => u.FullName ?? "Usuario");
            }

            _allAppointments.Clear();

            var culture = new System.Globalization.CultureInfo("es-ES");

            foreach (var entry in entries)
            {
                string appointmentType = string.IsNullOrWhiteSpace(entry.StudyName)
                    ? (entry.Status ?? "Estudio")
                    : entry.StudyName;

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
                    ? entry.PatientName
                    : (entry.RegisteredBy.HasValue && userNames.TryGetValue(entry.RegisteredBy.Value, out var name)
                        ? name
                        : (entry.OrderNumber.HasValue ? $"Orden #{entry.OrderNumber}" : "Sin asignar"));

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
        var newApptPage = new PatientAppointmentModal(_supabase);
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