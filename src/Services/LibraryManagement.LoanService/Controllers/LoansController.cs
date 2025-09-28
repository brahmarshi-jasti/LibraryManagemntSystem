using Microsoft.AspNetCore.Mvc;
using LibraryManagement.Shared.DTOs;
using LibraryManagement.LoanService.Services;

namespace LibraryManagement.LoanService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LoansController : ControllerBase
{
    private readonly ILoanService _loanService;
    private readonly ILogger<LoansController> _logger;

    public LoansController(ILoanService loanService, ILogger<LoansController> logger)
    {
        _loanService = loanService;
        _logger = logger;
    }

    /// <summary>
    /// Get all loans with filtering and pagination
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<LoanDto>>> GetLoans([FromQuery] LoanSearchDto searchDto)
    {
        try
        {
            if (searchDto.Page < 1) searchDto.Page = 1;
            if (searchDto.PageSize < 1 || searchDto.PageSize > 100) searchDto.PageSize = 10;

            var loans = await _loanService.GetAllLoansAsync(searchDto);
            return Ok(loans);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving loans");
            return StatusCode(500, "An error occurred while retrieving loans");
        }
    }

    /// <summary>
    /// Get a specific loan by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<LoanDto>> GetLoan(int id)
    {
        try
        {
            var loan = await _loanService.GetLoanByIdAsync(id);
            
            if (loan == null)
            {
                return NotFound($"Loan with ID {id} not found");
            }

            return Ok(loan);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving loan with ID {LoanId}", id);
            return StatusCode(500, "An error occurred while retrieving the loan");
        }
    }

    /// <summary>
    /// Get loans by user ID
    /// </summary>
    [HttpGet("user/{userId}")]
    public async Task<ActionResult<IEnumerable<LoanDto>>> GetLoansByUser(
        int userId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 10;

            var loans = await _loanService.GetLoansByUserIdAsync(userId, page, pageSize);
            return Ok(loans);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving loans for user {UserId}", userId);
            return StatusCode(500, "An error occurred while retrieving user loans");
        }
    }

    /// <summary>
    /// Get loans by book ID
    /// </summary>
    [HttpGet("book/{bookId}")]
    public async Task<ActionResult<IEnumerable<LoanDto>>> GetLoansByBook(
        int bookId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 10;

            var loans = await _loanService.GetLoansByBookIdAsync(bookId, page, pageSize);
            return Ok(loans);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving loans for book {BookId}", bookId);
            return StatusCode(500, "An error occurred while retrieving book loans");
        }
    }

    /// <summary>
    /// Get overdue loans
    /// </summary>
    [HttpGet("overdue")]
    public async Task<ActionResult<IEnumerable<LoanDto>>> GetOverdueLoans(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 10;

            var loans = await _loanService.GetOverdueLoansAsync(page, pageSize);
            return Ok(loans);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving overdue loans");
            return StatusCode(500, "An error occurred while retrieving overdue loans");
        }
    }

    /// <summary>
    /// Create a new loan
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<LoanDto>> CreateLoan([FromBody] CreateLoanDto createLoanDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var loan = await _loanService.CreateLoanAsync(createLoanDto);
            return CreatedAtAction(nameof(GetLoan), new { id = loan.Id }, loan);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid operation while creating loan");
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating loan");
            return StatusCode(500, "An error occurred while creating the loan");
        }
    }

    /// <summary>
    /// Return a loan
    /// </summary>
    [HttpPatch("{id}/return")]
    public async Task<ActionResult<LoanDto>> ReturnLoan(int id, [FromBody] ReturnLoanDto returnLoanDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var loan = await _loanService.ReturnLoanAsync(id, returnLoanDto);
            
            if (loan == null)
            {
                return NotFound($"Loan with ID {id} not found");
            }

            return Ok(loan);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid operation while returning loan {LoanId}", id);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error returning loan with ID {LoanId}", id);
            return StatusCode(500, "An error occurred while returning the loan");
        }
    }

    /// <summary>
    /// Renew a loan
    /// </summary>
    [HttpPatch("{id}/renew")]
    public async Task<IActionResult> RenewLoan(int id, [FromQuery] int additionalDays = 14)
    {
        try
        {
            var result = await _loanService.RenewLoanAsync(id, additionalDays);
            
            if (!result)
            {
                return BadRequest("Unable to renew loan");
            }

            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error renewing loan with ID {LoanId}", id);
            return StatusCode(500, "An error occurred while renewing the loan");
        }
    }

    /// <summary>
    /// Calculate fine for a loan
    /// </summary>
    [HttpGet("{id}/fine")]
    public async Task<ActionResult<decimal>> CalculateFine(int id)
    {
        try
        {
            var fine = await _loanService.CalculateFineAsync(id);
            return Ok(fine);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating fine for loan {LoanId}", id);
            return StatusCode(500, "An error occurred while calculating the fine");
        }
    }

    /// <summary>
    /// Pay fine for a loan
    /// </summary>
    [HttpPatch("{id}/pay-fine")]
    public async Task<IActionResult> PayFine(int id)
    {
        try
        {
            var result = await _loanService.PayFineAsync(id);
            
            if (!result)
            {
                return BadRequest("Unable to pay fine");
            }

            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error paying fine for loan {LoanId}", id);
            return StatusCode(500, "An error occurred while paying the fine");
        }
    }
}
