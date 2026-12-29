using Exploration.Contracts;
using Payment.Contracts;
using Recommendations.Core.UserGraph;
using Social.Contracts;

namespace Recommendations.Core.GraphBuilding;

public sealed class GraphBuildingService
{
    private readonly ISocialApi _socialApi;
    private readonly IExplorationApi _explorationApi;
    private readonly IPaymentApi _paymentApi;
    private readonly IUserGraph _userGraph;

    public GraphBuildingService(
        ISocialApi socialApi, IExplorationApi explorationApi, IPaymentApi paymentApi, IUserGraph userGraph)
    {
        _socialApi = socialApi;
        _explorationApi = explorationApi;
        _paymentApi = paymentApi;
        _userGraph = userGraph;
    }

    public async Task RebuildAsync()
    {
        var follows = await _socialApi.GetAllFollowsAsync();
        var memberships = await _socialApi.GetAllClubMembershipsAsync();
        var completions = await _explorationApi.GetAllTourCompletionsAsync();
        var purchases = await _paymentApi.GetTourPurchasesAsync(DateOnly.MinValue, DateOnly.MaxValue);

        await _userGraph.ReplaceAsync(follows, memberships, completions, purchases);
    }
}
