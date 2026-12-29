using System.ComponentModel.DataAnnotations;
using NpgsqlTypes;

namespace AdminWebApp.Models;

public class User
{
    public int Id { get; set; }
    [Required] public string FirstName { get; set; } = string.Empty;
    [Required] public string LastName { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool IsVerified { get; set; } = false;
    public DateTime TimeOfRegister { get; set; }
    public DateTime TimeOfLastActivity { get; set; }
    [Required] public string PasswordHash { get; set; } = string.Empty;
    public string? EmailVerificationHash { get; set; }
    public NpgsqlTsVector SearchVector { get; private set; } = null!;
}