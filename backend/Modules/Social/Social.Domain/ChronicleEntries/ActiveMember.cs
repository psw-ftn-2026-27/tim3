namespace Social.Domain.ChronicleEntries;

// A current member of the club and the number of chronicle entries they take part in.
public sealed record ActiveMember(Guid UserId, int Participations);
