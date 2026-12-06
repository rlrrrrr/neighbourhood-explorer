using NeighbourhoodExplorer.Api.Features.Geography;
using NeighbourhoodExplorer.Api.Features.PreferenceParsing;

namespace NeighbourhoodExplorer.Api.Features.Chat;

internal enum ReferencePlaceKind
{
    None,
    Neighborhood,
    District,
    Ambiguous,
    NotFound,
}

internal sealed record ReferencePlace(
    ReferencePlaceKind Kind,
    ChatPlace? Place,
    IReadOnlyList<ChatPlace> Candidates)
{
    public static readonly ReferencePlace None =
        new(ReferencePlaceKind.None, null, []);
}

internal static class ReferencePlaceResolver
{
    public static ReferencePlace Resolve(
        ChatPlaces places,
        string message,
        double referenceProbability)
    {
        if (referenceProbability < PreferenceThresholds.ReferencePossible)
        {
            return ReferencePlace.None;
        }

        var resolution = NeighborhoodNameMatcher.Resolve(places, message);
        return resolution.Kind switch
        {
            ReferenceResolutionKind.Neighborhood => new ReferencePlace(
                ReferencePlaceKind.Neighborhood,
                resolution.Candidates[0],
                resolution.Candidates),
            ReferenceResolutionKind.District => new ReferencePlace(
                ReferencePlaceKind.District,
                resolution.Candidates[0],
                resolution.Candidates),
            ReferenceResolutionKind.Ambiguous => new ReferencePlace(
                ReferencePlaceKind.Ambiguous,
                null,
                resolution.Candidates),
            _ when referenceProbability >= PreferenceThresholds.ReferenceCertain
                => new ReferencePlace(ReferencePlaceKind.NotFound, null, []),
            _ => ReferencePlace.None,
        };
    }
}
