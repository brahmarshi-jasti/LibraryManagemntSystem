using Microsoft.AspNetCore.Mvc.RazorPages;
using LibraryManagement.Web.Services;
using LibraryManagement.Shared.DTOs;

namespace LibraryManagement.Web.Pages;

public class IndexModel : PageModel
{
    private readonly IBookApiService _bookApiService;
    private readonly IUserApiService _userApiService;
    private readonly ILoanApiService _loanApiService;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(
        IBookApiService bookApiService,
        IUserApiService userApiService,
        ILoanApiService loanApiService,
        ILogger<IndexModel> logger)
    {
        _bookApiService = bookApiService;
        _userApiService = userApiService;
        _loanApiService = loanApiService;
        _logger = logger;
    }

    public int TotalBooks { get; set; }
    public int TotalMembers { get; set; }
    public int ActiveLoans { get; set; }
    public int OverdueLoans { get; set; }
    public IEnumerable<LoanDto> RecentLoans { get; set; } = new List<LoanDto>();

    public async Task OnGetAsync()
    {
        try
        {
            // Get statistics
            var books = await _bookApiService.GetBooksAsync(1, 1000);
            TotalBooks = books.Count();

            var users = await _userApiService.GetUsersAsync(1, 1000);
            TotalMembers = users.Count();

            var searchDto = new LoanSearchDto { Page = 1, PageSize = 1000, Status = "Active" };
            var activeLoans = await _loanApiService.GetLoansAsync(searchDto);
            ActiveLoans = activeLoans.Count();

            var overdueLoans = await _loanApiService.GetOverdueLoansAsync(1, 1000);
            OverdueLoans = overdueLoans.Count();

            // Get recent loans
            var recentSearchDto = new LoanSearchDto { Page = 1, PageSize = 10 };
            RecentLoans = await _loanApiService.GetLoansAsync(recentSearchDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading dashboard data");
            // Set default values
            TotalBooks = 0;
            TotalMembers = 0;
            ActiveLoans = 0;
            OverdueLoans = 0;
            RecentLoans = new List<LoanDto>();
        }
    }
}
