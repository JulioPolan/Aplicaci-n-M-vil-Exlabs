using System.Collections.ObjectModel;
using Ex_labs.Models;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using Supabase.Realtime;
using Supabase.Realtime.PostgresChanges;

namespace Ex_labs.Views;

public partial class DoctorsPage : ContentPage
{
    private readonly Supabase.Client _supabase;
    private readonly IServiceProvider _services;
    private UserRecord? _currentDoctor;
    private RealtimeChannel? _entriesChannel;
    private readonly ObservableCollection<AppointmentItem> _allAppointments = new();

    public ObservableCollection<AppointmentItem> FilteredAppointments { get; } = new();

    public int AppointmentCount => FilteredAppointments.Count;

    public string SearchText { get; set; } = string.Empty;

    public DoctorsPage(Supabase.Client supabase, IServiceProvider services, UserRecord? currentDoctor = null)
    {
        _supabase = supabase;
        _services = services;
        _currentDoctor = currentDoctor;
        InitializeComponent();
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadEntriesFromSupabaseAsync();
        await SubscribeToEntriesRealtimeAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        UnsubscribeFromEntriesRealtime();
    }

    private async Task SubscribeToEntriesRealtimeAsync()
    {
        try
        {
            await _supabase.InitializeAsync();

            if (_entriesChannel is not null)
            {
                return;
            }

            var channel = _supabase.Realtime.Channel("realtime", "public", "entries", null);

            channel.AddPostgresChangeHandler(
                PostgresChangesOptions.ListenType.All,
                async (_, _) =>
                {
                    await MainThread.InvokeOnMainThreadAsync(async () =>
                    {
                        await LoadEntriesFromSupabaseAsync();
                    });
                });

            await channel.Subscribe();
            _entriesChannel = channel;
        }
        catch
        {
            // Evitar interrumpir la vista si el socket tarda en conectar
        }
    }

    private void UnsubscribeFromEntriesRealtime()
    {
        try
        {
            if (_entriesChannel is not null)
            {
                _entriesChannel.Unsubscribe();
                _entriesChannel = null;
            }
        }
        catch
        {
            _entriesChannel = null;
        }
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

        UnsubscribeFromEntriesRealtime();

        _currentDoctor = null;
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

        var loginPage = _services.GetService<LoginPage>() ?? new LoginPage(_supabase, _services);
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

    private async Task LoadEntriesFromSupabaseAsync()
    {
        try
        {
            await _supabase.InitializeAsync();

            var response = await _supabase
                .From<LabEntryRecord>()
                .Order("order_number", Supabase.Postgrest.Constants.Ordering.Ascending)
                .Get();

            IEnumerable<LabEntryRecord> rows = response.Models;

            // Filtro estricto: solo entradas asignadas al médico autenticado
            if (_currentDoctor is not null)
            {
                string doctorIdStr = _currentDoctor.Id.ToString().Trim();
                string doctorName = (_currentDoctor.FullName ?? string.Empty).Trim();

                rows = rows.Where(e =>
                    (!string.IsNullOrWhiteSpace(doctorIdStr) &&
                     doctorIdStr != Guid.Empty.ToString() &&
                     !string.IsNullOrWhiteSpace(e.DoctorId) &&
                     string.Equals(e.DoctorId.Trim(), doctorIdStr, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(doctorName) &&
                     !string.IsNullOrWhiteSpace(e.DoctorName) &&
                     string.Equals(e.DoctorName.Trim(), doctorName, StringComparison.OrdinalIgnoreCase)));
            }
            else
            {
                rows = Enumerable.Empty<LabEntryRecord>();
            }

            _allAppointments.Clear();

            foreach (var entry in rows)
            {
                string patientName = string.IsNullOrWhiteSpace(entry.PatientName)
                    ? $"Orden #{entry.OrderNumber}"
                    : entry.PatientName.Trim();

                string studyAndStatus = string.IsNullOrWhiteSpace(entry.StudyName)
                    ? (entry.Status ?? "Entrada")
                    : $"{entry.StudyName.Trim()} · {entry.Status ?? "Abierto"}";

                string formattedDate = entry.DeliveryAt.HasValue
                    ? entry.DeliveryAt.Value.ToLocalTime().ToString("dd 'de' MMMM", new System.Globalization.CultureInfo("es-ES"))
                    : (entry.CreatedAt.HasValue
                        ? entry.CreatedAt.Value.ToLocalTime().ToString("dd 'de' MMMM", new System.Globalization.CultureInfo("es-ES"))
                        : "Sin fecha");

                string formattedTime = entry.DeliveryAt.HasValue
                    ? entry.DeliveryAt.Value.ToLocalTime().ToString("hh:mm tt", new System.Globalization.CultureInfo("es-ES"))
                    : (entry.CreatedAt.HasValue
                        ? entry.CreatedAt.Value.ToLocalTime().ToString("hh:mm tt", new System.Globalization.CultureInfo("es-ES"))
                        : "Sin hora");

                _allAppointments.Add(new AppointmentItem(patientName, studyAndStatus, formattedDate, formattedTime));
            }

            FilterAppointments();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudieron cargar las entradas: {ex.Message}", "OK");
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
            "Filtrar por estudio o estado",
            "Cancelar",
            null,
            "Todas",
            "Analisis de Sangre",
            "Abierto",
            "Cerrado");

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
            && (appointmentType is null || appointment.AppointmentType.Contains(appointmentType, StringComparison.OrdinalIgnoreCase)));

        FilteredAppointments.Clear();
        foreach (AppointmentItem appointment in results)
        {
            FilteredAppointments.Add(appointment);
        }

        OnPropertyChanged(nameof(AppointmentCount));
    }
}

[Table("entries")]
public sealed class LabEntryRecord : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; }

    [Column("order_number")]
    public int OrderNumber { get; set; }

    [Column("study_name")]
    public string? StudyName { get; set; }

    [Column("patient_name")]
    public string? PatientName { get; set; }

    [Column("patient_age")]
    public int? PatientAge { get; set; }

    [Column("patient_gender")]
    public string? PatientGender { get; set; }

    [Column("status")]
    public string? Status { get; set; }

    [Column("result_file_url")]
    public string? ResultFileUrl { get; set; }

    [Column("registered_by")]
    public string? RegisteredBy { get; set; }

    [Column("created_at")]
    public DateTime? CreatedAt { get; set; }

    [Column("delivery_at")]
    public DateTime? DeliveryAt { get; set; }

    [Column("study_id")]
    public string? StudyId { get; set; }

    [Column("doctor_id")]
    public string? DoctorId { get; set; }

    [Column("doctor_name")]
    public string? DoctorName { get; set; }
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