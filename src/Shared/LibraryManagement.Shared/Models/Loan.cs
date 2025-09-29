using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Shared.Models;

public class Loan
{
    public int Id { get; set; }
    
    [Required]
    public int UserId { get; set; }
    
    [Required]
    public int BookId { get; set; }
    
    public DateTime LoanDate { get; set; } = DateTime.UtcNow;
    
    public DateTime DueDate { get; set; }
    
    public DateTime? ReturnDate { get; set; }
    
    [StringLength(50)]
    public string Status { get; set; } = "Active"; // Active, Returned, Overdue
    
    public decimal? FineAmount { get; set; }
    
    public bool FinePaid { get; set; } = false;
    
    [StringLength(500)]
    public string Notes { get; set; } = string.Empty;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual Book Book { get; set; } = null!;
    
    public bool IsOverdue => DueDate < DateTime.UtcNow && ReturnDate == null;
    public int DaysOverdue => IsOverdue ? (DateTime.UtcNow - DueDate).Days : 0;
}
