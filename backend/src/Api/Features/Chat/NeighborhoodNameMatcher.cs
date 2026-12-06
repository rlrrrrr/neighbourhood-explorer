using System.Text;
using NeighbourhoodExplorer.Api.Features.PreferenceParsing;

namespace NeighbourhoodExplorer.Api.Features.Chat;

public enum ReferenceResolutionKind
{
    None,
    Neighborhood,
    District,
    Ambiguous,
}

public sealed record ReferenceResolution(
    ReferenceResolutionKind Kind,
    IReadOnlyList<ChatPlace> Candidates)
{
    public static readonly ReferenceResolution None = new(ReferenceResolutionKind.None, []);
}

public static class NeighborhoodNameMatcher
{
    private static readonly HashSet<string> NeighborhoodSuffixes =
        new(StringComparer.Ordinal) { "mahalle", "mahallesi" };

    public static ReferenceResolution ResolveExact(ChatPlaces places, string message)
    {
        var messageTokens = StripNeighborhoodSuffix(Tokens(TextNormalizer.Normalize(message)));
        if (messageTokens.Count == 0)
        {
            return ReferenceResolution.None;
        }

        var neighborhoodMatches = places.Neighborhoods
            .Where(place => NameTokens(place).SequenceEqual(messageTokens))
            .ToList();
        if (neighborhoodMatches.Count > 0)
        {
            return neighborhoodMatches.Count == 1
                ? new ReferenceResolution(ReferenceResolutionKind.Neighborhood, neighborhoodMatches)
                : new ReferenceResolution(ReferenceResolutionKind.Ambiguous, neighborhoodMatches);
        }

        var districtMatches = places.Districts
            .Where(place => NameTokens(place).SequenceEqual(messageTokens))
            .ToList();
        return districtMatches.Count switch
        {
            0 => ReferenceResolution.None,
            1 => new ReferenceResolution(ReferenceResolutionKind.District, districtMatches),
            _ => new ReferenceResolution(ReferenceResolutionKind.Ambiguous, districtMatches),
        };
    }

    public static ReferenceResolution Resolve(ChatPlaces places, string message)
    {
        var messageTokens = Tokens(TextNormalizer.Normalize(message));
        if (messageTokens.Count == 0)
        {
            return ReferenceResolution.None;
        }

        var neighborhoods = MatchPlaces(places.Neighborhoods, messageTokens);
        var districts = MatchPlaces(places.Districts, messageTokens);
        if (neighborhoods.Count == 0 && districts.Count == 0)
        {
            return ReferenceResolution.None;
        }

        var matchedDistrictIds = districts.Select(match => match.Place.Id).ToHashSet();
        var childrenOfNamedDistrict = neighborhoods
            .Where(match => match.Place.DistrictId is { } districtId
                && matchedDistrictIds.Contains(districtId))
            .ToList();
        if (childrenOfNamedDistrict.Count > 0)
        {
            return ResolveMatched(childrenOfNamedDistrict, ReferenceResolutionKind.Neighborhood);
        }

        var longestDistrict = districts.Count == 0 ? 0 : districts.Max(match => match.Tokens.Count);
        var longestNeighborhood = neighborhoods.Count == 0
            ? 0
            : neighborhoods.Max(match => match.Tokens.Count);

        return longestDistrict >= longestNeighborhood
            ? ResolveMatched(districts, ReferenceResolutionKind.District)
            : ResolveMatched(neighborhoods, ReferenceResolutionKind.Neighborhood);
    }

    private static ReferenceResolution ResolveMatched(
        IReadOnlyList<PlaceMatch> matches,
        ReferenceResolutionKind kind)
    {
        if (matches.Count == 0)
        {
            return ReferenceResolution.None;
        }

        var longest = matches.Max(match => match.Tokens.Count);
        var candidates = matches
            .Where(match => match.Tokens.Count == longest)
            .Select(match => match.Place)
            .GroupBy(place => place.Id)
            .Select(group => group.First())
            .OrderBy(place => place.Name, StringComparer.Ordinal)
            .ToList();

        return candidates.Count == 1
            ? new ReferenceResolution(kind, candidates)
            : new ReferenceResolution(ReferenceResolutionKind.Ambiguous, candidates);
    }

    private static List<PlaceMatch> MatchPlaces(
        IReadOnlyList<ChatPlace> places,
        IReadOnlyList<string> messageTokens) =>
        places
            .Select(place => new PlaceMatch(place, NameTokens(place)))
            .Where(match => match.Tokens.Count > 0
                && ContainsSequence(messageTokens, match.Tokens))
            .ToList();

    private static bool ContainsSequence(
        IReadOnlyList<string> haystack,
        IReadOnlyList<string> needle)
    {
        for (var start = 0; start <= haystack.Count - needle.Count; start++)
        {
            var found = true;
            for (var offset = 0; offset < needle.Count; offset++)
            {
                if (haystack[start + offset] != needle[offset])
                {
                    found = false;
                    break;
                }
            }

            if (found)
            {
                return true;
            }
        }

        return false;
    }

    private static IReadOnlyList<string> NameTokens(ChatPlace place) =>
        StripNeighborhoodSuffix(Tokens(place.NormalizedName));

    private static IReadOnlyList<string> StripNeighborhoodSuffix(IReadOnlyList<string> tokens) =>
        tokens.Count > 1 && NeighborhoodSuffixes.Contains(tokens[^1])
            ? tokens.Take(tokens.Count - 1).ToList()
            : tokens;

    private static IReadOnlyList<string> Tokens(string normalized)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();

        foreach (var character in normalized)
        {
            if (char.IsLetterOrDigit(character))
            {
                current.Append(character);
                continue;
            }

            if (current.Length > 0)
            {
                tokens.Add(current.ToString());
                current.Clear();
            }
        }

        if (current.Length > 0)
        {
            tokens.Add(current.ToString());
        }

        return tokens;
    }

    private sealed record PlaceMatch(ChatPlace Place, IReadOnlyList<string> Tokens);
}
