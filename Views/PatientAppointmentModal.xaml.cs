using System.Collections.ObjectModel;
using Ex_labs.Models;
using Ex_labs.Services;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using Entry = Ex_labs.Models.Entry;

namespace Ex_labs.Views;

public partial class PatientAppointmentModal : ContentPage
{
    private readonly Supabase.Client _supabase;
    private readonly PatientRecord? _currentPatient;
    private readonly BrevoEmailService _emailService = new();
    private UserRecord? _assignedDoctor;

    public ObservableCollection<Study> Studies { get; } = new();
    public ObservableCollection<TimeSlotOption> AvailableSlots { get; } = new();

    public string FixedPatientName { get; private set; } = "Paciente";
    public string AssignedDoctorName { get; private set; } = "Sin médico asignado";

    public PatientAppointmentModal(Supabase.Client supabase, PatientRecord? currentPatient = null)
    {
        _supabase = supabase;
        _currentPatient = currentPatient;

        FixedPatientName = BuildPatientDisplayName(_currentPatient);

        InitializeComponent();
        BindingContext = this;

        AppointmentDatePicker.Date = DateTime.Today;
        StudyPicker.ItemsSource = Studies;
        TimeSlotPicker.ItemsSource = AvailableSlots;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAssignedDoctorAsync();
        await LoadStudiesAsync();
        await RefreshTimeSlotsAsync();
    }

    private static string BuildPatientDisplayName(PatientRecord? patient)
    {
        if (patient is null)
            return "Paciente";

        string full = string.Join(" ",
            new[] { patient.FirstName, patient.PaternalLastName, patient.MaternalLastName }
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s!.Trim()));

        return string.IsNullOrWhiteSpace(full) ? "Paciente" : full;
    }

    private async Task LoadAssignedDoctorAsync()
    {
        try
        {
            await _supabase.InitializeAsync();

            Guid? assignedDoctorId = _currentPatient?.AssignedDoctorId;

            if (!assignedDoctorId.HasValue || assignedDoctorId.Value == Guid.Empty)
            {
                _assignedDoctor = null;
                AssignedDoctorName = "Sin médico asignado";
                OnPropertyChanged(nameof(AssignedDoctorName));
                return;
            }

            var response = await _supabase
                .From<UserRecord>()
                .Get();

            _assignedDoctor = response.Models.FirstOrDefault(u => u.Id == assignedDoctorId.Value);

            if (_assignedDoctor is not null && !string.IsNullOrWhiteSpace(_assignedDoctor.FullName))
            {
                AssignedDoctorName = _assignedDoctor.FullName.Trim();
            }
            else
            {
                AssignedDoctorName = "Sin médico asignado";
            }

            OnPropertyChanged(nameof(AssignedDoctorName));
        }
        catch
        {
            AssignedDoctorName = "Sin médico asignado";
            OnPropertyChanged(nameof(AssignedDoctorName));
        }
    }

    private async Task LoadStudiesAsync()
    {
        try
        {
            await _supabase.InitializeAsync();

            var response = await _supabase
                .From<Study>()
                .Order("name", Supabase.Postgrest.Constants.Ordering.Ascending)
                .Get();

            var loadedStudies = response.Models
                .Where(s => s.IsActive != false && !string.IsNullOrWhiteSpace(s.Name))
                .ToList();

            MainThread.BeginInvokeOnMainThread(() =>
            {
                Studies.Clear();
                foreach (var study in loadedStudies)
                {
                    Studies.Add(study);
                }

                if (Studies.Count > 0 && StudyPicker.SelectedIndex < 0)
                {
                    StudyPicker.SelectedIndex = 0;
                }
            });
        }
        catch (Exception ex)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                ShowError($"No se pudieron cargar los estudios: {ex.Message}");
            });
        }
    }

    private async void OnDateSelected(object sender, DateChangedEventArgs e)
    {
        await RefreshTimeSlotsAsync();
    }

    private async Task RefreshTimeSlotsAsync()
    {
        ValidationErrorLabel.IsVisible = false;
        AvailableSlots.Clear();

        DateTime selectedDate = AppointmentDatePicker.Date ?? DateTime.Today;
        var targetDate = DateOnly.FromDateTime(selectedDate);

        HashSet<TimeOnly> takenTimes = new();

        try
        {
            await _supabase.InitializeAsync();
            var existing = await _supabase
                .From<Entry>()
                .Get();

            foreach (var entry in existing.Models)
            {
                if (!entry.DeliveryAt.HasValue)
                {
                    continue;
                }

                DateTime local = entry.DeliveryAt.Value.ToLocalTime().DateTime;
                if (DateOnly.FromDateTime(local) == targetDate)
                {
                    takenTimes.Add(TimeOnly.FromDateTime(local));
                }
            }
        }
        catch
        {
            // Si falla la consulta de horarios ocupados, se muestran todos los bloques
        }

        // Bloques de 15 minutos de 08:00 a 18:00
        var current = new TimeSpan(8, 0, 0);
        var endOfDay = new TimeSpan(18, 0, 0);
        var step = TimeSpan.FromMinutes(15);

        while (current + step <= endOfDay)
        {
            var startOnly = TimeOnly.FromTimeSpan(current);
            if (!takenTimes.Contains(startOnly))
            {
                var endOnly = TimeOnly.FromTimeSpan(current + step);
                AvailableSlots.Add(new TimeSlotOption(
                    startOnly,
                    endOnly,
                    $"{startOnly:HH:mm} - {endOnly:HH:mm}"));
            }

            current += step;
        }

        TimeSlotPicker.SelectedItem = AvailableSlots.FirstOrDefault();
    }

    private async Task<int> GetNextOrderNumberAsync()
    {
        try
        {
            var existing = await _supabase
                .From<Entry>()
                .Select("order_number")
                .Get();

            int maxOrder = existing.Models
                .Where(e => e.OrderNumber.HasValue)
                .Select(e => e.OrderNumber!.Value)
                .DefaultIfEmpty(1000)
                .Max();

            return maxOrder + 1;
        }
        catch
        {
            return (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() % 1_000_000) + 1000;
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        ValidationErrorLabel.IsVisible = false;

        if (!int.TryParse(PatientAgeEntry.Text?.Trim(), out int patientAge) || patientAge <= 0 || patientAge > 120)
        {
            ShowError("Ingresa una edad válida para el paciente.");
            return;
        }

        if (StudyPicker.SelectedItem is not Study study)
        {
            ShowError("Selecciona un tipo de cita o estudio.");
            return;
        }

        if (TimeSlotPicker.SelectedItem is not TimeSlotOption slot)
        {
            ShowError("Selecciona un horario disponible.");
            return;
        }

        DateTime baseDate = (AppointmentDatePicker.Date ?? DateTime.Today).Date;
        DateTime localSlotStart = baseDate.Add(slot.StartTime.ToTimeSpan());
        var deliveryOffset = new DateTimeOffset(localSlotStart, TimeZoneInfo.Local.GetUtcOffset(localSlotStart));

        try
        {
            SaveButton.IsEnabled = false;
            SaveButton.Text = "Agendando...";

            await _supabase.InitializeAsync();

            int nextOrderNumber = await GetNextOrderNumberAsync();

            string? doctorIdValue = _assignedDoctor is not null
                ? _assignedDoctor.Id.ToString()
                : (_currentPatient?.AssignedDoctorId is Guid g && g != Guid.Empty ? g.ToString() : null);

            string? doctorNameValue = _assignedDoctor is not null && !string.IsNullOrWhiteSpace(_assignedDoctor.FullName)
                ? _assignedDoctor.FullName.Trim()
                : null;

            string genderValue = !string.IsNullOrWhiteSpace(_currentPatient?.Gender)
                ? _currentPatient!.Gender!.Trim()
                : "Masculino";

            var entry = new Entry
            {
                OrderNumber = nextOrderNumber,
                StudyId = study.Id,
                StudyName = study.Name,
                PatientName = FixedPatientName,
                PatientAge = (short)patientAge,
                PatientGender = genderValue,
                DoctorId = doctorIdValue,
                DoctorName = doctorNameValue,
                Status = "Abierto",
                DeliveryAt = deliveryOffset,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            await _supabase.From<Entry>().Insert(entry);

            bool emailSent = await _emailService.SendAppointmentConfirmationAsync(
                recipientEmail: _currentPatient?.Email,
                patientName: FixedPatientName,
                studyName: study.Name ?? "Cita",
                doctorName: AssignedDoctorName,
                appointmentDateText: baseDate.ToString("dd/MM/yyyy"),
                timeSlotLabel: slot.Label,
                orderNumber: nextOrderNumber);

            string alertMessage = emailSent && !string.IsNullOrWhiteSpace(_currentPatient?.Email)
                ? $"Horario reservado: {slot.Label}\nCorreo de confirmación enviado a {_currentPatient.Email}."
                : $"Horario reservado: {slot.Label}\n(No se pudo enviar el correo de confirmación).";

            await DisplayAlert("Cita agendada", alertMessage, "Aceptar");
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            ShowError($"Error al guardar la cita: {ex.Message}");
        }
        finally
        {
            SaveButton.IsEnabled = true;
            SaveButton.Text = "Agendar";
        }
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private void ShowError(string message)
    {
        ValidationErrorLabel.Text = message;
        ValidationErrorLabel.IsVisible = true;
    }
}

public sealed record TimeSlotOption(TimeOnly StartTime, TimeOnly EndTime, string Label);

[Table("users")]
public sealed class UserRecord : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; }

    [Column("full_name")]
    public string? FullName { get; set; }

    [Column("username")]
    public string? Username { get; set; }

    [Column("email")]
    public string? Email { get; set; }

    [Column("role")]
    public string? Role { get; set; }

    [Column("phone")]
    public string? Phone { get; set; }

    [Column("is_active")]
    public bool? IsActive { get; set; }

    [Column("password_hash")]
    public string? PasswordHash { get; set; }
}