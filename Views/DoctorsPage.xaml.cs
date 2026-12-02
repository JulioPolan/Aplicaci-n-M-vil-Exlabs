using System.Collections.ObjectModel;

namespace Ex_labs.Views;

public partial class DoctorsPage : ContentPage
{
    private readonly ObservableCollection<AppointmentItem> _allAppointments = new();

    public ObservableCollection<AppointmentItem> FilteredAppointments { get; } = new();

    public int AppointmentCount => FilteredAppointments.Count;

    public string SearchText { get; set; } = string.Empty;

    public DoctorsPage()
    {
        InitializeComponent();
        LoadAppointments();
        BindingContext = this;
    }

    private void LoadAppointments()
    {
        _allAppointments.Add(new AppointmentItem("María González", "Consulta de seguimiento", "Hoy, 15 de octubre", "09:00 a. m."));
        _allAppointments.Add(new AppointmentItem("Carlos Ramírez", "Resultados de laboratorio", "Hoy, 15 de octubre", "10:30 a. m."));
        _allAppointments.Add(new AppointmentItem("Sofía Torres", "Consulta general", "Hoy, 15 de octubre", "12:00 p. m."));
        _allAppointments.Add(new AppointmentItem("Miguel Herrera", "Control de tratamiento", "Hoy, 15 de octubre", "03:00 p. m."));
        _allAppointments.Add(new AppointmentItem("Valentina Cruz", "Primera consulta", "Mañana, 16 de octubre", "08:30 a. m."));

        FilterAppointments();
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
        await Navigation.PushAsync(new Appointments_Doctor());
    }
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
