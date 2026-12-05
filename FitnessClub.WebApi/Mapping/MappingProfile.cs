using AutoMapper;
using LW4.FitnessClub.DTOs.Auth;
using LW4.FitnessClub.DTOs.Memberships;
using LW4.FitnessClub.DTOs.Sessions;
using LW4.FitnessClub.DTOs.Trainers;
using LW4.FitnessClub.Models;

namespace LW4.FitnessClub.Mapping
{
    // Профіль AutoMapper: DTO ↔ документи MongoDB
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<Trainer, TrainerResponseDto>();
            CreateMap<CreateTrainerDto, Trainer>();
            CreateMap<UpdateTrainerDto, Trainer>();

            CreateMap<ClientMembership, MembershipResponseDto>()
                .ForMember(d => d.IsExpired, o => o.MapFrom(s => s.EndDate.Date < DateTime.Today));
            CreateMap<CreateMembershipDto, ClientMembership>()
                .ForMember(d => d.RemainingVisits, o => o.MapFrom(s => s.TotalVisits));
            CreateMap<UpdateMembershipDto, ClientMembership>();

            CreateMap<SessionPrice, SessionPriceDto>();
            CreateMap<TrainingSession, SessionResponseDto>();
            CreateMap<BookSessionDto, TrainingSession>();
            CreateMap<UpdateSessionDto, TrainingSession>();

            CreateMap<User, UserResponseDto>();
        }
    }
}
