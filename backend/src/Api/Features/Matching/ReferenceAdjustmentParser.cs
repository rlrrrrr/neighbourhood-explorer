namespace NeighbourhoodExplorer.Api.Features.Matching;

public static class ReferenceAdjustmentParser
{
    public static bool TryParse(string? value, out ReferenceAdjustment adjustment)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "same":
                adjustment = ReferenceAdjustment.Same;
                return true;
            case "more":
                adjustment = ReferenceAdjustment.More;
                return true;
            case "less":
                adjustment = ReferenceAdjustment.Less;
                return true;
            default:
                adjustment = default;
                return false;
        }
    }
}
