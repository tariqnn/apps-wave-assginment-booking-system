using AutoMapper;
using BookingManagement.Application.Bookings.Dtos;
using BookingManagement.Domain.Entities;

namespace BookingManagement.Application.Bookings.Mapping;

public class BookingMappingProfile : Profile
{
    public BookingMappingProfile()
    {
        CreateMap<Booking, BookingDto>()
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status.ToString()));
    }
}
