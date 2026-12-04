using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Ex_labs.Models;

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