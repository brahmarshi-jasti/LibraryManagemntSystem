using System.ComponentModel.DataAnnotations;

namespace LibraryManagement.Shared.DTOs;

public class LoanDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int BookId { get; set; }
    public DateTime LoanDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? ReturnDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal? FineAmount { get; set; }
    public bool FinePaid { get; set; }
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    // Related data
    public UserDto? User { get; set; }
    public BookDto? Book { get; set; }
    
    public bool IsOverdue => DueDate < DateTime.UtcNow && ReturnDate == null;
    public int DaysOverdue => IsOverdue ? (DateTime.UtcNow - DueDate).Days : 0;
}

public class CreateLoanDto
{
    [Required]
    public int UserId { get; set; }
    
    [Required]
    public int BookId { get; set; }
    
    public DateTime DueDate { get; set; }
    
    [StringLength(500)]
    public string Notes { get; set; } = string.Empty;
}

public class ReturnLoanDto
{
    public DateTime ReturnDate { get; set; } = DateTime.UtcNow;
    
    public decimal? FineAmount { get; set; }
    
    [StringLength(500)]
    public string Notes { get; set; } = string.Empty;
}

public class LoanSearchDto
{
    public int? UserId { get; set; }
    public int? BookId { get; set; }
    public string? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public bool? IsOverdue { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
