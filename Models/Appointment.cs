using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Ex_labs.Views;

[Table("appointments")]
public class Appointment : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; }

    [Column("appointment_code")]
    public int AppointmentCode { get; set; }

    [Column("patient_id")]
    public Guid? PatientId { get; set; }

    [Column("doctor_id")]
    public Guid? DoctorId { get; set; }

    [Column("appointment_date")]
    public DateOnly? AppointmentDate { get; set; }

    [Column("start_time")]
    public TimeOnly? StartTime { get; set; }

    [Column("end_time")]
    public TimeOnly? EndTime { get; set; }

    [Column("reason")]
    public string? Reason { get; set; }

    [Column("status")]
    public string? Status { get; set; }

    [Column("created_at")]
    public DateTimeOffset? CreatedAt { get; set; }

    [Column("updated_at")]
    public DateTimeOffset? UpdatedAt { get; set; }
}