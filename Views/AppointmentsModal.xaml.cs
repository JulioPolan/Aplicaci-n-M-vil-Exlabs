using System.Collections.ObjectModel;
using System.Net.Http.Json;

namespace Ex_labs.Views;

public partial class Appointments_Doctor : ContentPage
{
    // Usa 10.0.2.2 en el emulador de Android para apuntar a localhost de tu PC
    private const string ApiBaseUrl = "http://10.0.2.2:3000/api";
    private static readonly HttpClient _httpClient = new();

    public ObservableCollection<SelectOptionItem> Patients { get; } = new();
    public ObservableCollection<SelectOptionItem> Doctors { get; } = new();
    public ObservableCollection<StudyCatalogOption> StudyCatalog { get; } = new();
    public ObservableCollection<StudyCatalogOption> SelectedStudies { get; } = new();

    public Appointments_Doctor()
    {
        InitializeComponent();
        BindingContext = this;

        SeedCatalogs();

        PatientPicker.ItemsSource = Patients;
        DoctorPicker.ItemsSource = Doctors;
        StudyPicker.ItemsSource = StudyCatalog;

        DeliveryDatePicker.Date = DateTime.Today;
        DeliveryTimePicker.Time = new TimeSpan(12, 0, 0);

        UpdateTotalCost();
    }

    private void SeedCatalogs()
    {
        Patients.Add(new SelectOptionItem("p-1", "Burch Castro", 57, "Masculino"));
        Patients.Add(new SelectOptionItem("p-2", "Ulrika Eke", 53, "Femenino"));
        Patients.Add(new SelectOptionItem("p-3", "Stacee Wellan", 76, "Femenino"));
        Patients.Add(new SelectOptionItem("p-4", "Fulanito Detal", 42, "Masculino"));
        Patients.Add(new SelectOptionItem("p-5", "Nissie Pentony", 32, "Masculino"));

        Doctors.Add(new SelectOptionItem("d-1", "Dr. Alejandro Mendoza"));
        Doctors.Add(new SelectOptionItem("d-2", "Dra. Sofía Navarro"));
        Doctors.Add(new SelectOptionItem("d-3", "Dr. Ricardo Valdez"));

        var defaultStudy = new StudyCatalogOption("s-1", "Analisis de Sangre", 50.00m, "2 Hrs");
        StudyCatalog.Add(defaultStudy);
        StudyCatalog.Add(new StudyCatalogOption("s-2", "Quimica Sanguinea", 120.00m, "4 Hrs"));
        StudyCatalog.Add(new StudyCatalogOption("s-3", "Examen General de Orina", 35.00m, "1 Hr"));

        SelectedStudies.Add(defaultStudy);
    }

    private void OnAddStudyClicked(object sender, EventArgs e)
    {
        if (StudyPicker.SelectedItem is not StudyCatalogOption selected)
        {
            return;
        }

        if (!SelectedStudies.Any(s => s.Id == selected.Id))
        {
            SelectedStudies.Add(selected);
            UpdateTotalCost();
        }

        ValidationErrorLabel.IsVisible = false;
    }

    private void OnRemoveStudyClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is StudyCatalogOption study)
        {
            SelectedStudies.Remove(study);
            UpdateTotalCost();
        }
    }

    private void UpdateTotalCost()
    {
        decimal total = SelectedStudies.Sum(s => s.Cost);
        TotalCostLabel.Text = $"${total:0.00}";
    }

    private async void OnQuickAddPatientClicked(object sender, EventArgs e)
    {
        string? name = await DisplayPromptAsync("Nuevo Paciente", "Nombre completo del paciente:", "Agregar", "Cancelar", "ej. Juan Pérez");
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        var newPatient = new SelectOptionItem($"p-{Patients.Count + 1}", name.Trim(), 30, "Masculino");
        Patients.Add(newPatient);
        PatientPicker.SelectedItem = newPatient;
    }

    private async void OnQuickAddDoctorClicked(object sender, EventArgs e)
    {
        string? name = await DisplayPromptAsync("Nuevo Médico", "Nombre completo del médico:", "Agregar", "Cancelar", "ej. Dr. Carlos Ruiz");
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        var newDoctor = new SelectOptionItem($"d-{Doctors.Count + 1}", name.Trim());
        Doctors.Add(newDoctor);
        DoctorPicker.SelectedItem = newDoctor;
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        ValidationErrorLabel.IsVisible = false;

        if (PatientPicker.SelectedItem is not SelectOptionItem patient)
        {
            ShowError("Selecciona un paciente antes de guardar.");
            return;
        }

        if (SelectedStudies.Count == 0)
        {
            ShowError("Agrega al menos un estudio a la entrada.");
            return;
        }

        var doctor = DoctorPicker.SelectedItem as SelectOptionItem;
        DateTime selectedDate = DeliveryDatePicker.Date ?? DateTime.Today;
        TimeSpan selectedTime = DeliveryTimePicker.Time ?? TimeSpan.Zero;
        DateTime deliveryDateTime = selectedDate.Add(selectedTime);

        var deliveryMethods = new List<string>();
        if (PrintedCheckBox.IsChecked) deliveryMethods.Add("Impreso");
        if (EmailCheckBox.IsChecked) deliveryMethods.Add("Correo Electronico");
        if (WhatsappCheckBox.IsChecked) deliveryMethods.Add("Whatsapp");

        var payload = new
        {
            patientId = patient.Id,
            patientName = patient.Name,
            patientAge = patient.Age ?? 30,
            patientGender = patient.Gender ?? "Masculino",
            doctorId = doctor?.Id ?? string.Empty,
            doctorName = doctor?.Name ?? "Sin asignar",
            studies = SelectedStudies.Select(s => new
            {
                id = s.Id,
                name = s.Name,
                cost = s.Cost,
                approxTime = s.ApproxTime
            }).ToList(),
            deliveryAt = deliveryDateTime.ToString("yyyy-MM-dd HH:mm:ss"),
            deliveryMethods
        };

        try
        {
            SaveButton.IsEnabled = false;
            SaveButton.Text = "Guardando...";

            HttpResponseMessage response = await _httpClient.PostAsJsonAsync($"{ApiBaseUrl}/entries", payload);

            if (!response.IsSuccessStatusCode)
            {
                ShowError($"Error del servidor ({(int)response.StatusCode}) al guardar la entrada.");
                return;
            }

            await DisplayAlert("Guardado", "La entrada se registró correctamente.", "Aceptar");
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            ShowError($"No se pudo conectar con Node.js: {ex.Message}");
        }
        finally
        {
            SaveButton.IsEnabled = true;
            SaveButton.Text = "Guardar";
        }
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        if (Navigation.NavigationStack.Count > 1)
        {
            await Navigation.PopAsync();
        }
        else if (Application.Current is not null)
        {
            Application.Current.MainPage = new NavigationPage(new DoctorsPage());
        }
    }

    private void ShowError(string message)
    {
        ValidationErrorLabel.Text = message;
        ValidationErrorLabel.IsVisible = true;
    }
}

public sealed record SelectOptionItem(string Id, string Name, int? Age = null, string? Gender = null);

public sealed record StudyCatalogOption(string Id, string Name, decimal Cost, string ApproxTime)
{
    public string CostFormatted => $"${Cost:0.00}";
}