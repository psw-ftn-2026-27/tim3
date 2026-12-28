using AutoMapper;
using Games.Application.Chains;
using Games.Application.SocialChallengeAuthoring;
using Games.Domain.Chains;
using Games.Domain.SocialChallenges;

namespace Games.Application;

public sealed class GamesMapperProfile : Profile
{
    public GamesMapperProfile()
    {
        CreateMap<ChainMembership, ChainMembershipDto>();
        CreateMap<SocialChallenge, SocialChallengeDto>()
            .ForCtorParam(nameof(SocialChallengeDto.PeopleRequired), options => options.MapFrom(socialChallenge =>
                socialChallenge.Gathering.PeopleRequired))
            .ForCtorParam(nameof(SocialChallengeDto.GatheringRadius), options => options.MapFrom(socialChallenge =>
                socialChallenge.Gathering.Radius))
            .ForCtorParam(nameof(SocialChallengeDto.ExperienceGained), options => options.MapFrom(socialChallenge =>
                socialChallenge.Completion.ExperienceGained))
            .ForCtorParam(nameof(SocialChallengeDto.EndMessage), options => options.MapFrom(socialChallenge =>
                socialChallenge.Completion.EndMessage))
            .ForCtorParam(nameof(SocialChallengeDto.Latitude), options => options.MapFrom(socialChallenge =>
                socialChallenge.Location == null ? (double?)null : socialChallenge.Location.Latitude))
            .ForCtorParam(nameof(SocialChallengeDto.Longitude), options => options.MapFrom(socialChallenge =>
                socialChallenge.Location == null ? (double?)null : socialChallenge.Location.Longitude));
    }
}
