using Social.Domain.Profiles;

namespace Social.Application.Profiles;

public sealed record RelationDto(RelationKind Kind, Guid? RequestId, DateTime? AvailableFrom)
{
    public static RelationDto From(Relation relation)
    {
        return new RelationDto(relation.Kind, relation.RequestId, relation.AvailableFrom);
    }
}
