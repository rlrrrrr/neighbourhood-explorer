using NeighbourhoodExplorer.Api.Features.Matching;

namespace NeighbourhoodExplorer.Api.Features.Chat;

public static class DistrictReferenceProfile
{
    public static IReadOnlyDictionary<string, double> Compute(
        IReadOnlyList<long> neighborhoodIds,
        IReadOnlyList<NeighborhoodMetricValues> values,
        IReadOnlyDictionary<long, double> populations)
    {
        var included = neighborhoodIds.ToHashSet();
        var weightedValues = new Dictionary<string, (double Sum, double Weight)>(StringComparer.Ordinal);

        foreach (var neighborhood in values)
        {
            if (!included.Contains(neighborhood.NeighborhoodId))
            {
                continue;
            }

            var weight = populations.GetValueOrDefault(neighborhood.NeighborhoodId);
            if (weight <= 0 || !double.IsFinite(weight))
            {
                weight = 1;
            }

            foreach (var entry in neighborhood.NormalizedValues)
            {
                if (!double.IsFinite(entry.Value))
                {
                    continue;
                }

                var current = weightedValues.GetValueOrDefault(entry.Key);
                weightedValues[entry.Key] = (
                    current.Sum + Math.Clamp(entry.Value, 0, 1) * weight,
                    current.Weight + weight);
            }
        }

        return weightedValues
            .Where(entry => entry.Value.Weight > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value.Sum / entry.Value.Weight,
                StringComparer.Ordinal);
    }
}
