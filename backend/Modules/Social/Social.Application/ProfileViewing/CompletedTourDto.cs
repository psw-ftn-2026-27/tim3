namespace Social.Application.ProfileViewing;

// One completed tour shown in the earned-identity block, mirroring Exploration's contract shape
// into Social's own Application DTO so the contract type never crosses the HTTP boundary.
public sealed record CompletedTourDto(string Name, string Difficulty);
