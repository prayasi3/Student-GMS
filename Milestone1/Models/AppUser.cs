using SQLite;

namespace Milestone1.Models;

/// <summary>The one teacher account. Only hashes are stored, never plain text.</summary>
public class AppUser
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Unique, Collation("NOCASE")]
    public string Username { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string RecoveryCodeHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}