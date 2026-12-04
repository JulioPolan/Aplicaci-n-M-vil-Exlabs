using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Ex_labs.Models;

[Table("patients")]
public class PatientRecord : BaseModel
{
    [PrimaryKey("id", false)]
    public Guid Id { get; set; }

    [Column("patient_code")]
    public int PatientCode { get; set; }

    [Column("paternal_last_name")]
    public string? PaternalLastName { get; set; }

    [Column("maternal_last_name")]
    public string? MaternalLastName { get; set; }

    [Column("first_name")]
    public string? FirstName { get; set; }

    [Column("email")]
    public string? Email { get; set; }

    [Column("password_hash")]
    public string? PasswordHash { get; set; }
}