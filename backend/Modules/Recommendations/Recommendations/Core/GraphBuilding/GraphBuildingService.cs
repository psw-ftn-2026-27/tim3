using Recommendations.Core.UserGraph;
using Social.Contracts;

namespace Recommendations.Core.GraphBuilding;

public sealed class GraphBuildingService
{
    private readonly ISocialApi _socialApi;
    private readonly IUserGraph _userGraph;

    public GraphBuildingService(ISocialApi socialApi, IUserGraph userGraph)
    {
        _socialApi = socialApi;
        _userGraph = userGraph;
    }

    public async Task RebuildAsync()
    {
        var follows = await _socialApi.GetAllFollowsAsync();
        var memberships = await _socialApi.GetAllClubMembershipsAsync();

        await _userGraph.ReplaceAsync(follows, memberships);
    }
}
