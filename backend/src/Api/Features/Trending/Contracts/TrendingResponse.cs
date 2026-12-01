namespace NeighbourhoodExplorer.Api.Features.Trending.Contracts;

public sealed record TrendingResponse(
    IReadOnlyList<TrendingNeighborhoodResponse> Items,
    string MethodVersion);
