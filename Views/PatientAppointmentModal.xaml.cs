using System.Collections.ObjectModel;
using Ex_labs.Models;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using Entry = Ex_labs.Models.Entry;

namespace Ex_labs.Views;

public partial class PatientAppointmentModal : ContentPage
{
    private readonly Supabase.Client _supabase;
    private readonly PatientRecord? _currentPatient;

    public ObservableCollection<Study> Studies { get; } = new();
    public ObservableCollection<TimeSlotOption> AvailableSlots { get; } = new();

    public PatientAppointmentModal(Supabase.Client supabase, PatientRecord? currentPatient = null)
    {
        _supabase = supabase;
        _currentPatient = currentPatient;
        InitializeComponent();
        BindingContext = this;

        AppointmentDatePicker.Date = DateTime.Today;
        StudyPicker.ItemsSource = Studies;
        TimeSlotPicker.ItemsSource = AvailableSlots;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadStudiesAsync();
        await RefreshTimeSlotsAsync();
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

    private async Task<UserRecord?> GetDefaultUserAsync()
    {
        try
        {
            var response = await _supabase
                .From<UserRecord>()
                .Order("created_at", Supabase.Postgrest.Constants.Ordering.Ascending)
                .Get();

            return response.Models.FirstOrDefault(u => u.IsActive != false)
                   ?? response.Models.FirstOrDefault();
        }
        catch
        {
            return null;
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        ValidationErrorLabel.IsVisible = false;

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
            UserRecord? user = await GetDefaultUserAsync();

            string patientName = _currentPatient is not null
                ? $"{_currentPatient.FirstName} {_currentPatient.PaternalLastName}".Trim()
                : (!string.IsNullOrWhiteSpace(user?.FullName)
                    ? user.FullName!
                    : (!string.IsNullOrWhiteSpace(user?.Username) ? user.Username! : "Paciente"));

            var entry = new Entry
            {
                OrderNumber = nextOrderNumber,
                StudyId = study.Id,
                StudyName = study.Name,
                PatientName = patientName,
                PatientAge = 30,
                PatientGender = "Masculino",
                RegisteredBy = user?.Id,
                Status = "Abierto",
                DeliveryAt = deliveryOffset,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            await _supabase.From<Entry>().Insert(entry);

            await DisplayAlert("Cita agendada", $"Horario reservado: {slot.Label}", "Aceptar");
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