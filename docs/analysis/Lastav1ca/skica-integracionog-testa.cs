// SKICA — NIJE deo test-suite-a. Dokumentuje rešenje za nalaz G1 iz
// analiza-kvaliteta-testova.md. Fajl stoji u docs/ i ne kompajlira se (van Explorer.slnx).
//
// Rupa: grana "isFollower = true" u ProfileViewingQueries.GetProfileAsync nije
// integraciono pokrivena, pa bi bag tipa "isFollower uvek false" prošao ceo suite.
//
// Ovaj test je diskriminišuć naspram postojećeg
//   A_non_follower_sees_the_basic_identity_and_the_everyone_segments_but_not_the_followers_only_ones
// koji za NEPRATIOCA očekuje da je followers-only readiness status == null.
//
// Oslanja se na postojeće seed-ove, bez ijednog novog:
//   - ThirdExplorer VEĆ prati FourthExplorer
//     (ProfileSeed.ThirdExplorerFollowingFourthExplorerAndAnotherUser)
//   - FourthExplorer ima Everyone bio + FollowersOnly readiness status sa ne-praznom
//     vrednošću
//     (ProfileSeed.FourthExplorerFollowingThirdExplorerAndAUserWhoDoesNotFollowBack)

[Fact]
public async Task A_follower_sees_the_followers_only_identity_segment_a_non_follower_does_not()
{
    // Arrange
    // (1) Meta ima ne-prazan FollowersOnly segment (readiness status).
    var viewed = ProfileSeed.FourthExplorerFollowingThirdExplorerAndAUserWhoDoesNotFollowBack;
    // (2) Usmerena veza: gledalac PRATI metu, i gledalac != vlasnik.
    var client = Factory.CreateClientFor(WellKnownUsers.ThirdExplorer, "explorer");

    // Act
    var response = await client.GetAsync($"/api/social/profiles/{viewed.UserId}");

    // Assert
    response.StatusCode.Should().Be(HttpStatusCode.OK);
    var profile = await response.Content.ReadFromJsonAsync<ViewedProfileDto>(JsonOptions);

    // Everyone segment je i dalje tu...
    profile!.Bio.Should().Be(viewed.Bio.Text);
    // (3) ...a FollowersOnly segment je sad PRISUTAN i jednak vrednosti mete
    //     (diskriminišuća tvrdnja naspram testa za nepratioca, gde je == null).
    profile.ReadinessStatus.Should().Be(viewed.ReadinessStatus.Text);
}
