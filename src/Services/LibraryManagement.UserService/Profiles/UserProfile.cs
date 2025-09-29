using AutoMapper;
using LibraryManagement.Shared.Models;
using LibraryManagement.Shared.DTOs;

namespace LibraryManagement.UserService.Profiles;

public class UserProfile : Profile
{
    public UserProfile()
    {
        CreateMap<User, UserDto>();
        CreateMap<CreateUserDto, User>();
        CreateMap<UpdateUserDto, User>()
            .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));
    }
}
