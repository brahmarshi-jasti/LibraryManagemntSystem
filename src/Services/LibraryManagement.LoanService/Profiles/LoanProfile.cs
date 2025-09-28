using AutoMapper;
using LibraryManagement.Shared.Models;
using LibraryManagement.Shared.DTOs;

namespace LibraryManagement.LoanService.Profiles;

public class LoanProfile : Profile
{
    public LoanProfile()
    {
        CreateMap<Loan, LoanDto>()
            .ForMember(dest => dest.User, opt => opt.MapFrom(src => src.User))
            .ForMember(dest => dest.Book, opt => opt.MapFrom(src => src.Book));
        
        CreateMap<CreateLoanDto, Loan>();
        
        CreateMap<User, UserDto>();
        CreateMap<Book, BookDto>();
    }
}
