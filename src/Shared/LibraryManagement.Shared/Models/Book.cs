using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Shared.Models;

public class Book
{
    public int Id { get; set; }
    
    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;
    
    [Required]
    [StringLength(100)]
    public string Author { get; set; } = string.Empty;
    
    [Required]
    [StringLength(20)]
    public string ISBN { get; set; } = string.Empty;
    
    [StringLength(100)]
    public string Publisher { get; set; } = string.Empty;
    
    public DateTime PublishedDate { get; set; }
    
    [StringLength(50)]
    public string Category { get; set; } = string.Empty;
    
    public int TotalCopies { get; set; }
    
    public int AvailableCopies { get; set; }
    
    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual ICollection<Loan> Loans { get; set; } = new List<Loan>();
}
