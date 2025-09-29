using Microsoft.EntityFrameworkCore;
using AutoMapper;
using LibraryManagement.Infrastructure.Data;
using LibraryManagement.Infrastructure.Services;
using LibraryManagement.Shared.Models;
using LibraryManagement.Shared.DTOs;

namespace LibraryManagement.LoanService.Services;

public interface ILoanService
{
    Task<IEnumerable<LoanDto>> GetAllLoansAsync(LoanSearchDto searchDto);
    Task<LoanDto?> GetLoanByIdAsync(int id);
    Task<IEnumerable<LoanDto>> GetLoansByUserIdAsync(int userId, int page = 1, int pageSize = 10);
    Task<IEnumerable<LoanDto>> GetLoansByBookIdAsync(int bookId, int page = 1, int pageSize = 10);
    Task<IEnumerable<LoanDto>> GetOverdueLoansAsync(int page = 1, int pageSize = 10);
    Task<LoanDto> CreateLoanAsync(CreateLoanDto createLoanDto);
    Task<LoanDto?> ReturnLoanAsync(int id, ReturnLoanDto returnLoanDto);
    Task<bool> RenewLoanAsync(int id, int additionalDays = 14);
    Task<decimal> CalculateFineAsync(int loanId);
    Task<bool> PayFineAsync(int loanId);
}

public class LoanService : ILoanService
{
    private readonly LibraryDbContext _context;
    private readonly IMapper _mapper;
    private readonly ICacheService _cacheService;
    private readonly IBookServiceClient _bookServiceClient;
    private readonly ILogger<LoanService> _logger;
    private const decimal FinePerDay = 0.50m; // $0.50 per day

    public LoanService(
        LibraryDbContext context, 
        IMapper mapper, 
        ICacheService cacheService,
        IBookServiceClient bookServiceClient,
        ILogger<LoanService> logger)
    {
        _context = context;
        _mapper = mapper;
        _cacheService = cacheService;
        _bookServiceClient = bookServiceClient;
        _logger = logger;
    }

    public async Task<IEnumerable<LoanDto>> GetAllLoansAsync(LoanSearchDto searchDto)
    {
        var cacheKey = CacheKeys.LoansList(searchDto.Page, searchDto.PageSize, searchDto.Status);
        var cachedLoans = await _cacheService.GetAsync<IEnumerable<LoanDto>>(cacheKey);
        
        if (cachedLoans != null && searchDto.UserId == null && searchDto.BookId == null && 
            searchDto.FromDate == null && searchDto.ToDate == null && searchDto.IsOverdue == null)
        {
            _logger.LogInformation("Retrieved loans from cache for page {Page}, pageSize {PageSize}, status {Status}", 
                searchDto.Page, searchDto.PageSize, searchDto.Status);
            return cachedLoans;
        }

        var query = _context.Loans
            .Include(l => l.User)
            .Include(l => l.Book)
            .AsQueryable();

        // Apply filters
        if (searchDto.UserId.HasValue)
            query = query.Where(l => l.UserId == searchDto.UserId.Value);
        
        if (searchDto.BookId.HasValue)
            query = query.Where(l => l.BookId == searchDto.BookId.Value);
        
        if (!string.IsNullOrEmpty(searchDto.Status))
            query = query.Where(l => l.Status.ToLower() == searchDto.Status.ToLower());
        
        if (searchDto.FromDate.HasValue)
            query = query.Where(l => l.LoanDate >= searchDto.FromDate.Value);
        
        if (searchDto.ToDate.HasValue)
            query = query.Where(l => l.LoanDate <= searchDto.ToDate.Value);
        
        if (searchDto.IsOverdue.HasValue && searchDto.IsOverdue.Value)
            query = query.Where(l => l.DueDate < DateTime.UtcNow && l.ReturnDate == null);

        var loans = await query
            .OrderByDescending(l => l.LoanDate)
            .Skip((searchDto.Page - 1) * searchDto.PageSize)
            .Take(searchDto.PageSize)
            .ToListAsync();

        var loanDtos = _mapper.Map<IEnumerable<LoanDto>>(loans);
        
        // Cache only if it's a simple query without filters
        if (searchDto.UserId == null && searchDto.BookId == null && 
            searchDto.FromDate == null && searchDto.ToDate == null && searchDto.IsOverdue == null)
        {
            await _cacheService.SetAsync(cacheKey, loanDtos, TimeSpan.FromMinutes(10));
        }
        
        _logger.LogInformation("Retrieved {Count} loans from database", loans.Count);
        return loanDtos;
    }

    public async Task<LoanDto?> GetLoanByIdAsync(int id)
    {
        var cacheKey = CacheKeys.LoanById(id);
        var cachedLoan = await _cacheService.GetAsync<LoanDto>(cacheKey);
        
        if (cachedLoan != null)
        {
            _logger.LogInformation("Retrieved loan {LoanId} from cache", id);
            return cachedLoan;
        }

        var loan = await _context.Loans
            .Include(l => l.User)
            .Include(l => l.Book)
            .FirstOrDefaultAsync(l => l.Id == id);
        
        if (loan == null)
        {
            _logger.LogWarning("Loan with ID {LoanId} not found", id);
            return null;
        }

        var loanDto = _mapper.Map<LoanDto>(loan);
        await _cacheService.SetAsync(cacheKey, loanDto, TimeSpan.FromMinutes(30));
        
        _logger.LogInformation("Retrieved loan {LoanId} from database", id);
        return loanDto;
    }

    public async Task<IEnumerable<LoanDto>> GetLoansByUserIdAsync(int userId, int page = 1, int pageSize = 10)
    {
        var loans = await _context.Loans
            .Include(l => l.User)
            .Include(l => l.Book)
            .Where(l => l.UserId == userId)
            .OrderByDescending(l => l.LoanDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var loanDtos = _mapper.Map<IEnumerable<LoanDto>>(loans);
        
        _logger.LogInformation("Retrieved {Count} loans for user {UserId}", loans.Count, userId);
        return loanDtos;
    }

    public async Task<IEnumerable<LoanDto>> GetLoansByBookIdAsync(int bookId, int page = 1, int pageSize = 10)
    {
        var loans = await _context.Loans
            .Include(l => l.User)
            .Include(l => l.Book)
            .Where(l => l.BookId == bookId)
            .OrderByDescending(l => l.LoanDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var loanDtos = _mapper.Map<IEnumerable<LoanDto>>(loans);
        
        _logger.LogInformation("Retrieved {Count} loans for book {BookId}", loans.Count, bookId);
        return loanDtos;
    }

    public async Task<IEnumerable<LoanDto>> GetOverdueLoansAsync(int page = 1, int pageSize = 10)
    {
        var loans = await _context.Loans
            .Include(l => l.User)
            .Include(l => l.Book)
            .Where(l => l.DueDate < DateTime.UtcNow && l.ReturnDate == null)
            .OrderBy(l => l.DueDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var loanDtos = _mapper.Map<IEnumerable<LoanDto>>(loans);
        
        _logger.LogInformation("Retrieved {Count} overdue loans", loans.Count);
        return loanDtos;
    }

    public async Task<LoanDto> CreateLoanAsync(CreateLoanDto createLoanDto)
    {
        // Verify user exists and is active
        var user = await _context.Users.FindAsync(createLoanDto.UserId);
        if (user == null || !user.IsActive)
        {
            throw new InvalidOperationException("User not found or inactive");
        }

        // Verify book exists and is available
        var book = await _context.Books.FindAsync(createLoanDto.BookId);
        if (book == null)
        {
            throw new InvalidOperationException("Book not found");
        }

        if (book.AvailableCopies <= 0)
        {
            throw new InvalidOperationException("Book is not available for loan");
        }

        // Check if user has reached loan limit (e.g., 5 books)
        var activeLoansCount = await _context.Loans
            .CountAsync(l => l.UserId == createLoanDto.UserId && l.ReturnDate == null);
        
        var maxLoans = user.MembershipType.ToLower() == "premium" ? 10 : 5;
        if (activeLoansCount >= maxLoans)
        {
            throw new InvalidOperationException($"User has reached the maximum loan limit of {maxLoans} books");
        }

        // Check if user has overdue books
        var hasOverdueBooks = await _context.Loans
            .AnyAsync(l => l.UserId == createLoanDto.UserId && l.DueDate < DateTime.UtcNow && l.ReturnDate == null);
        
        if (hasOverdueBooks)
        {
            throw new InvalidOperationException("User has overdue books and cannot borrow more until they are returned");
        }

        var loan = _mapper.Map<Loan>(createLoanDto);
        loan.LoanDate = DateTime.UtcNow;
        loan.Status = "Active";
        loan.CreatedAt = DateTime.UtcNow;
        loan.UpdatedAt = DateTime.UtcNow;

        // If no due date specified, set default (14 days for standard, 21 for premium)
        if (loan.DueDate == default)
        {
            var loanPeriod = user.MembershipType.ToLower() == "premium" ? 21 : 14;
            loan.DueDate = DateTime.UtcNow.AddDays(loanPeriod);
        }

        _context.Loans.Add(loan);

        // Update book availability
        book.AvailableCopies--;
        book.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Update book service
        await _bookServiceClient.UpdateBookAvailabilityAsync(book.Id, -1);

        // Load related data for response
        await _context.Entry(loan)
            .Reference(l => l.User)
            .LoadAsync();
        await _context.Entry(loan)
            .Reference(l => l.Book)
            .LoadAsync();

        var loanDto = _mapper.Map<LoanDto>(loan);
        
        // Cache the new loan
        var cacheKey = CacheKeys.LoanById(loan.Id);
        await _cacheService.SetAsync(cacheKey, loanDto, TimeSpan.FromMinutes(30));
        
        _logger.LogInformation("Created new loan with ID {LoanId} for user {UserId} and book {BookId}", 
            loan.Id, loan.UserId, loan.BookId);
        
        return loanDto;
    }

    public async Task<LoanDto?> ReturnLoanAsync(int id, ReturnLoanDto returnLoanDto)
    {
        var loan = await _context.Loans
            .Include(l => l.User)
            .Include(l => l.Book)
            .FirstOrDefaultAsync(l => l.Id == id);
        
        if (loan == null)
        {
            _logger.LogWarning("Loan with ID {LoanId} not found for return", id);
            return null;
        }

        if (loan.ReturnDate != null)
        {
            throw new InvalidOperationException("Loan has already been returned");
        }

        loan.ReturnDate = returnLoanDto.ReturnDate;
        loan.Status = "Returned";
        loan.UpdatedAt = DateTime.UtcNow;

        // Calculate fine if overdue
        if (loan.DueDate < returnLoanDto.ReturnDate)
        {
            var overdueDays = (returnLoanDto.ReturnDate - loan.DueDate).Days;
            loan.FineAmount = overdueDays * FinePerDay;
        }

        if (returnLoanDto.FineAmount.HasValue)
        {
            loan.FineAmount = returnLoanDto.FineAmount.Value;
        }

        if (!string.IsNullOrEmpty(returnLoanDto.Notes))
        {
            loan.Notes = returnLoanDto.Notes;
        }

        // Update book availability
        var book = loan.Book;
        book.AvailableCopies++;
        book.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Update book service
        await _bookServiceClient.UpdateBookAvailabilityAsync(book.Id, 1);

        var loanDto = _mapper.Map<LoanDto>(loan);
        
        // Update cache
        var cacheKey = CacheKeys.LoanById(id);
        await _cacheService.SetAsync(cacheKey, loanDto, TimeSpan.FromMinutes(30));
        
        _logger.LogInformation("Returned loan with ID {LoanId}", id);
        return loanDto;
    }

    public async Task<bool> RenewLoanAsync(int id, int additionalDays = 14)
    {
        var loan = await _context.Loans.FindAsync(id);
        
        if (loan == null)
        {
            _logger.LogWarning("Loan with ID {LoanId} not found for renewal", id);
            return false;
        }

        if (loan.ReturnDate != null)
        {
            _logger.LogWarning("Cannot renew loan {LoanId} - already returned", id);
            return false;
        }

        // Check if loan can be renewed (not overdue, no holds on book, etc.)
        if (loan.DueDate < DateTime.UtcNow)
        {
            _logger.LogWarning("Cannot renew overdue loan {LoanId}", id);
            return false;
        }

        loan.DueDate = loan.DueDate.AddDays(additionalDays);
        loan.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Update cache
        var loanDto = _mapper.Map<LoanDto>(loan);
        var cacheKey = CacheKeys.LoanById(id);
        await _cacheService.SetAsync(cacheKey, loanDto, TimeSpan.FromMinutes(30));
        
        _logger.LogInformation("Renewed loan {LoanId} for {Days} additional days", id, additionalDays);
        return true;
    }

    public async Task<decimal> CalculateFineAsync(int loanId)
    {
        var loan = await _context.Loans.FindAsync(loanId);
        
        if (loan == null)
        {
            return 0;
        }

        if (loan.ReturnDate == null && loan.DueDate < DateTime.UtcNow)
        {
            var overdueDays = (DateTime.UtcNow - loan.DueDate).Days;
            return overdueDays * FinePerDay;
        }

        if (loan.ReturnDate != null && loan.DueDate < loan.ReturnDate)
        {
            var overdueDays = (loan.ReturnDate.Value - loan.DueDate).Days;
            return overdueDays * FinePerDay;
        }

        return loan.FineAmount ?? 0;
    }

    public async Task<bool> PayFineAsync(int loanId)
    {
        var loan = await _context.Loans.FindAsync(loanId);
        
        if (loan == null)
        {
            _logger.LogWarning("Loan with ID {LoanId} not found for fine payment", loanId);
            return false;
        }

        if (loan.FineAmount == null || loan.FineAmount <= 0)
        {
            _logger.LogWarning("No fine to pay for loan {LoanId}", loanId);
            return false;
        }

        loan.FinePaid = true;
        loan.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Fine paid for loan {LoanId}. Amount: {Amount}", loanId, loan.FineAmount);
        return true;
    }
}
