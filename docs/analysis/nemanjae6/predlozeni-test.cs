// Dodaje se u TourAuthoringCommandTests.
[Fact]
public async Task Explorer_cannot_add_a_transport_time_to_another_authors_tour()
{
    var tour = TourSeed.FortressWalk;
    var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

    var response = await client.PostAsJsonAsync(
        $"/api/exploration/tours/{tour.Id}/transport-times", new TransportTimeDto(TransportMode.Walking, 120));

    response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    using var assertContext = Factory.CreateContext<ExplorationDbContext>();
    assertContext.Tours.Single(stored => stored.Id == tour.Id).TransportTimes.Should().BeEmpty();
}
