using Microsoft.EntityFrameworkCore;
using AutoMapper;
using LibraryManagement.Infrastructure.Data;
using LibraryManagement.Infrastructure.Services;
using LibraryManagement.Shared.Models;
using LibraryManagement.Shared.DTOs;

namespace LibraryManagement.UserService.Services;

public interface IUserService
{
    Task<IEnumerable<UserDto>> GetAllUsersAsync(int page = 1, int pageSize = 10);
    Task<UserDto?> GetUserByIdAsync(int id);
    Task<UserDto?> GetUserByEmailAsync(string email);
    Task<UserDto> CreateUserAsync(CreateUserDto createUserDto);
    Task<UserDto?> UpdateUserAsync(int id, UpdateUserDto updateUserDto);
    Task<bool> DeleteUserAsync(int id);
    Task<IEnumerable<UserDto>> SearchUsersAsync(string searchTerm, int page = 1, int pageSize = 10);
    Task<bool> DeactivateUserAsync(int id);
    Task<bool> ActivateUserAsync(int id);
    Task<IEnumerable<UserDto>> GetActiveUsersAsync(int page = 1, int pageSize = 10);
}

public class UserService : IUserService
{
    private readonly LibraryDbContext _context;
    private readonly IMapper _mapper;
    private readonly ICacheService _cacheService;
    private readonly ILogger<UserService> _logger;

    public UserService(LibraryDbContext context, IMapper mapper, ICacheService cacheService, ILogger<UserService> logger)
    {
        _context = context;
        _mapper = mapper;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<IEnumerable<UserDto>> GetAllUsersAsync(int page = 1, int pageSize = 10)
    {
        var cacheKey = CacheKeys.UsersList(page, pageSize);
        var cachedUsers = await _cacheService.GetAsync<IEnumerable<UserDto>>(cacheKey);
        
        if (cachedUsers != null)
        {
            _logger.LogInformation("Retrieved users from cache for page {Page}, pageSize {PageSize}", page, pageSize);
            return cachedUsers;
        }

        var users = await _context.Users
            .OrderBy(u => u.LastName)
            .ThenBy(u => u.FirstName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var userDtos = _mapper.Map<IEnumerable<UserDto>>(users);
        
        await _cacheService.SetAsync(cacheKey, userDtos, TimeSpan.FromMinutes(15));
        
        _logger.LogInformation("Retrieved {Count} users from database for page {Page}, pageSize {PageSize}", 
            users.Count, page, pageSize);
        
        return userDtos;
    }

    public async Task<UserDto?> GetUserByIdAsync(int id)
    {
        var cacheKey = CacheKeys.UserById(id);
        var cachedUser = await _cacheService.GetAsync<UserDto>(cacheKey);
        
        if (cachedUser != null)
        {
            _logger.LogInformation("Retrieved user {UserId} from cache", id);
            return cachedUser;
        }

        var user = await _context.Users.FindAsync(id);
        
        if (user == null)
        {
            _logger.LogWarning("User with ID {UserId} not found", id);
            return null;
        }

        var userDto = _mapper.Map<UserDto>(user);
        await _cacheService.SetAsync(cacheKey, userDto, TimeSpan.FromHours(1));
        
        _logger.LogInformation("Retrieved user {UserId} from database", id);
        return userDto;
    }

    public async Task<UserDto?> GetUserByEmailAsync(string email)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
        
        if (user == null)
        {
            _logger.LogWarning("User with email {Email} not found", email);
            return null;
        }

        var userDto = _mapper.Map<UserDto>(user);
        
        // Cache by ID as well
        var cacheKey = CacheKeys.UserById(user.Id);
        await _cacheService.SetAsync(cacheKey, userDto, TimeSpan.FromHours(1));
        
        _logger.LogInformation("Retrieved user with email {Email} from database", email);
        return userDto;
    }

    public async Task<UserDto> CreateUserAsync(CreateUserDto createUserDto)
    {
        // Check if email already exists
        var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == createUserDto.Email.ToLower());
        if (existingUser != null)
        {
            throw new InvalidOperationException($"User with email {createUserDto.Email} already exists");
        }

        var user = _mapper.Map<User>(createUserDto);
        user.MembershipStartDate = DateTime.UtcNow;
        user.CreatedAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var userDto = _mapper.Map<UserDto>(user);
        
        // Cache the new user
        var cacheKey = CacheKeys.UserById(user.Id);
        await _cacheService.SetAsync(cacheKey, userDto, TimeSpan.FromHours(1));
        
        // Invalidate list caches
        await InvalidateListCaches();
        
        _logger.LogInformation("Created new user with ID {UserId}", user.Id);
        return userDto;
    }

    public async Task<UserDto?> UpdateUserAsync(int id, UpdateUserDto updateUserDto)
    {
        var user = await _context.Users.FindAsync(id);
        
        if (user == null)
        {
            _logger.LogWarning("User with ID {UserId} not found for update", id);
            return null;
        }

        // Check email uniqueness if email is being updated
        if (!string.IsNullOrEmpty(updateUserDto.Email) && updateUserDto.Email.ToLower() != user.Email.ToLower())
        {
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == updateUserDto.Email.ToLower());
            if (existingUser != null)
            {
                throw new InvalidOperationException($"User with email {updateUserDto.Email} already exists");
            }
        }

        // Update only non-null properties
        if (!string.IsNullOrEmpty(updateUserDto.FirstName))
            user.FirstName = updateUserDto.FirstName;
        if (!string.IsNullOrEmpty(updateUserDto.LastName))
            user.LastName = updateUserDto.LastName;
        if (!string.IsNullOrEmpty(updateUserDto.Email))
            user.Email = updateUserDto.Email;
        if (!string.IsNullOrEmpty(updateUserDto.PhoneNumber))
            user.PhoneNumber = updateUserDto.PhoneNumber;
        if (!string.IsNullOrEmpty(updateUserDto.Address))
            user.Address = updateUserDto.Address;
        if (!string.IsNullOrEmpty(updateUserDto.MembershipType))
            user.MembershipType = updateUserDto.MembershipType;
        if (updateUserDto.MembershipEndDate.HasValue)
            user.MembershipEndDate = updateUserDto.MembershipEndDate.Value;
        if (updateUserDto.IsActive.HasValue)
            user.IsActive = updateUserDto.IsActive.Value;

        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var userDto = _mapper.Map<UserDto>(user);
        
        // Update cache
        var cacheKey = CacheKeys.UserById(id);
        await _cacheService.SetAsync(cacheKey, userDto, TimeSpan.FromHours(1));
        
        // Invalidate list caches
        await InvalidateListCaches();
        
        _logger.LogInformation("Updated user with ID {UserId}", id);
        return userDto;
    }

    public async Task<bool> DeleteUserAsync(int id)
    {
        var user = await _context.Users.FindAsync(id);
        
        if (user == null)
        {
            _logger.LogWarning("User with ID {UserId} not found for deletion", id);
            return false;
        }

        // Check if user has active loans
        var hasActiveLoans = await _context.Loans.AnyAsync(l => l.UserId == id && l.ReturnDate == null);
        if (hasActiveLoans)
        {
            _logger.LogWarning("Cannot delete user with ID {UserId} - has active loans", id);
            return false;
        }

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();

        // Remove from cache
        var cacheKey = CacheKeys.UserById(id);
        await _cacheService.RemoveAsync(cacheKey);
        
        // Invalidate list caches
        await InvalidateListCaches();
        
        _logger.LogInformation("Deleted user with ID {UserId}", id);
        return true;
    }

    public async Task<IEnumerable<UserDto>> SearchUsersAsync(string searchTerm, int page = 1, int pageSize = 10)
    {
        var query = _context.Users.AsQueryable();
        
        if (!string.IsNullOrEmpty(searchTerm))
        {
            var lowerSearchTerm = searchTerm.ToLower();
            query = query.Where(u => 
                u.FirstName.ToLower().Contains(lowerSearchTerm) ||
                u.LastName.ToLower().Contains(lowerSearchTerm) ||
                u.Email.ToLower().Contains(lowerSearchTerm) ||
                u.PhoneNumber.Contains(searchTerm));
        }

        var users = await query
            .OrderBy(u => u.LastName)
            .ThenBy(u => u.FirstName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var userDtos = _mapper.Map<IEnumerable<UserDto>>(users);
        
        _logger.LogInformation("Found {Count} users matching search term '{SearchTerm}'", users.Count, searchTerm);
        return userDtos;
    }

    public async Task<bool> DeactivateUserAsync(int id)
    {
        var user = await _context.Users.FindAsync(id);
        
        if (user == null)
        {
            _logger.LogWarning("User with ID {UserId} not found for deactivation", id);
            return false;
        }

        // Check if user has active loans
        var hasActiveLoans = await _context.Loans.AnyAsync(l => l.UserId == id && l.ReturnDate == null);
        if (hasActiveLoans)
        {
            _logger.LogWarning("Cannot deactivate user with ID {UserId} - has active loans", id);
            return false;
        }

        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Update cache
        var userDto = _mapper.Map<UserDto>(user);
        var cacheKey = CacheKeys.UserById(id);
        await _cacheService.SetAsync(cacheKey, userDto, TimeSpan.FromHours(1));
        
        _logger.LogInformation("Deactivated user with ID {UserId}", id);
        return true;
    }

    public async Task<bool> ActivateUserAsync(int id)
    {
        var user = await _context.Users.FindAsync(id);
        
        if (user == null)
        {
            _logger.LogWarning("User with ID {UserId} not found for activation", id);
            return false;
        }

        user.IsActive = true;
        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Update cache
        var userDto = _mapper.Map<UserDto>(user);
        var cacheKey = CacheKeys.UserById(id);
        await _cacheService.SetAsync(cacheKey, userDto, TimeSpan.FromHours(1));
        
        _logger.LogInformation("Activated user with ID {UserId}", id);
        return true;
    }

    public async Task<IEnumerable<UserDto>> GetActiveUsersAsync(int page = 1, int pageSize = 10)
    {
        var users = await _context.Users
            .Where(u => u.IsActive)
            .OrderBy(u => u.LastName)
            .ThenBy(u => u.FirstName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var userDtos = _mapper.Map<IEnumerable<UserDto>>(users);
        
        _logger.LogInformation("Retrieved {Count} active users for page {Page}, pageSize {PageSize}", 
            users.Count, page, pageSize);
        
        return userDtos;
    }

    private async Task InvalidateListCaches()
    {
        // In a real implementation, you might want to use Redis pattern-based deletion
        // For now, this is a placeholder
        await Task.CompletedTask;
    }
}
