using System.Collections.ObjectModel;

namespace Ex_labs.Views;

public partial class PatientPage : ContentPage
{
    private readonly ObservableCollection<PatientAppointmentItem> _allAppointments = new();

    public ObservableCollection<PatientAppointmentItem> FilteredAppointments { get; } = new();

    public int AppointmentCount => FilteredAppointments.Count;

    public string SearchText { get; set; } = string.Empty;

    public PatientPage()
    {
        InitializeComponent();
        LoadPatientAppointments();
        BindingContext = this;
    }

    private void LoadPatientAppointments()
    {
        _allAppointments.Add(new PatientAppointmentItem(
            appointmentType: "Análisis de Sangre",
            date: "Hoy, 2 de diciembre",
            timeShort: "09:00",
            amPm: "a. m.",
            doctorName: "Dr. Alejandro Mendoza",
            deliveryMethod: "Whatsapp y Correo"));

        _allAppointments.Add(new PatientAppointmentItem(
            appointmentType: "Química Sanguínea",
            date: "Hoy, 2 de diciembre",
            timeShort: "11:30",
            amPm: "a. m.",
            doctorName: "Dra. Sofía Navarro",
            deliveryMethod: "Correo Electrónico"));

        _allAppointments.Add(new PatientAppointmentItem(
            appointmentType: "Consulta de seguimiento",
            date: "Mañana, 3 de diciembre",
            timeShort: "03:00",
            amPm: "p. m.",
            doctorName: "Dr. Ricardo Valdez",
            deliveryMethod: "Impreso"));

        _allAppointments.Add(new PatientAppointmentItem(
            appointmentType: "Examen General de Orina",
            date: "Viernes, 5 de diciembre",
            timeShort: "08:15",
            amPm: "a. m.",
            doctorName: "Dra. Sofía Navarro",
            deliveryMethod: "Whatsapp"));

        FilterAppointments();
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
            $"Fecha: {appointment.Date}\nHora: {appointment.TimeShort} {appointment.AmPm}\nMédico: {appointment.DoctorName}\nEntrega: {appointment.DeliveryMethod}",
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