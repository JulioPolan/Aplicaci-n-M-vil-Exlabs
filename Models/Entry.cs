using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Ex_labs.Models;

[Table("entries")]
public sealed class Entry : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; }

    [Column("order_number")]
    public int? OrderNumber { get; set; }

    [Column("study_name")]
    public string? StudyName { get; set; }

    [Column("patient_name")]
    public string? PatientName { get; set; }

    [Column("patient_age")]
    public short? PatientAge { get; set; }

    [Column("patient_gender")]
    public string? PatientGender { get; set; }

    [Column("status")]
    public string? Status { get; set; }

    [Column("result_file_url")]
    public string? ResultFileUrl { get; set; }

    [Column("registered_by")]
    public Guid? RegisteredBy { get; set; }

    [Column("created_at")]
    public DateTimeOffset? CreatedAt { get; set; }

    [Column("delivery_at")]
    public DateTimeOffset? DeliveryAt { get; set; }

    [Column("updated_at")]
    public DateTimeOffset? UpdatedAt { get; set; }

    [Column("study_id")]
    public Guid? StudyId { get; set; }

    [Column("doctor_id")]
    public string? DoctorId { get; set; }

    [Column("doctor_name")]
    public string? DoctorName { get; set; }
}