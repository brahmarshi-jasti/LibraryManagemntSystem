using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Shared.Models;

public class User
{
    public int Id { get; set; }
    
    [Required]
    [StringLength(100)]
    public string FirstName { get; set; } = string.Empty;
    
    [Required]
    [StringLength(100)]
    public string LastName { get; set; } = string.Empty;
    
    [Required]
    [EmailAddress]
    [StringLength(200)]
    public string Email { get; set; } = string.Empty;
    
    [Phone]
    [StringLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;
    
    [StringLength(500)]
    public string Address { get; set; } = string.Empty;
    
    [Required]
    [StringLength(50)]
    public string MembershipType { get; set; } = "Standard";
    
    public DateTime MembershipStartDate { get; set; } = DateTime.UtcNow;
    
    public DateTime MembershipEndDate { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    // Authentication fields
    [Required]
    [StringLength(255)]
    public string PasswordHash { get; set; } = string.Empty;
    
    [StringLength(100)]
    public string? PasswordResetToken { get; set; }
    
    public DateTime? PasswordResetTokenExpiry { get; set; }
    
    public DateTime? LastLoginAt { get; set; }
    
    [StringLength(50)]
    public string Role { get; set; } = "Member"; // Member, Librarian, Admin
    
    // Navigation properties
    public virtual ICollection<Loan> Loans { get; set; } = new List<Loan>();
    
    public string FullName => $"{FirstName} {LastName}";
}
