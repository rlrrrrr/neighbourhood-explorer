using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using NeighbourhoodExplorer.Api.Features.Matching;

namespace NeighbourhoodExplorer.Api.Tests;

public class MatchingEndpointTests(MetricsApiFixture fixture) : IClassFixture<MetricsApiFixture>
{
    [Fact]
    public async Task Match_ranks_neighborhoods_by_weighted_satisfaction()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 34,
                preferences = new[]
                {
                    new { metricKey = "population_density", weight = 1.0, target = "high" },
                },
                limit = 20,
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<MatchResponse>();
        Assert.NotNull(payload);
        Assert.Equal("match-v1", payload.MethodVersion);
        Assert.Equal(
            [fixture.FenerbahceNeighborhoodId, fixture.ModaNeighborhoodId],
            payload.Results.Select(result => result.NeighborhoodId.ToString()));
        Assert.DoesNotContain(
            payload.Results,
            result => result.NeighborhoodId.ToString() == fixture.KizilayNeighborhoodId);

        var best = payload.Results[0];
        Assert.Equal(0.75, best.Score, 10);
        Assert.Equal(1, best.Coverage, 10);
        Assert.False(best.IsPartial);
        Assert.Equal(["population_density"], best.Strengths);
        Assert.Empty(best.Weaknesses);
        var contribution = Assert.Single(best.Contributions);
        Assert.Equal("population_density", contribution.MetricKey);
        Assert.Equal(0.75, contribution.Contribution, 10);
        Assert.Equal(0.75, contribution.Normalized, 10);
    }

    [Fact]
    public async Task Match_honours_a_low_target()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 34,
                preferences = new[]
                {
                    new { metricKey = "population_density", weight = 1.0, target = "low" },
                },
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<MatchResponse>();
        Assert.NotNull(payload);
        Assert.Equal(fixture.ModaNeighborhoodId, payload.Results[0].NeighborhoodId.ToString());
        Assert.Equal(0.5, payload.Results[0].Score, 10);
        Assert.Equal(0.25, payload.Results[1].Score, 10);
        Assert.Equal(["population_density"], payload.Results[1].Weaknesses);
    }

    [Fact]
    public async Task Match_applies_the_limit()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 34,
                preferences = new[]
                {
                    new { metricKey = "population_density", weight = 1.0, target = "high" },
                },
                limit = 1,
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<MatchResponse>();
        Assert.NotNull(payload);
        var result = Assert.Single(payload.Results);
        Assert.Equal(fixture.FenerbahceNeighborhoodId, result.NeighborhoodId.ToString());
    }

    [Fact]
    public async Task Match_rejects_an_unknown_metric()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 34,
                preferences = new[]
                {
                    new { metricKey = "unknown_metric", weight = 1.0, target = "high" },
                },
            });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "unknown_metric");
    }

    [Fact]
    public async Task Match_rejects_an_invalid_weight()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 34,
                preferences = new[]
                {
                    new { metricKey = "population_density", weight = 2.0, target = "high" },
                },
            });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "invalid_weight");
    }

    [Fact]
    public async Task Match_rejects_a_duplicate_metric()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 34,
                preferences = new[]
                {
                    new { metricKey = "population_density", weight = 1.0, target = "high" },
                    new { metricKey = "population_density", weight = 0.5, target = "low" },
                },
            });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "duplicate_metric");
    }

    [Fact]
    public async Task Match_rejects_a_request_without_a_scorable_preference()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 34,
                preferences = new[]
                {
                    new { metricKey = "population_density", weight = 1.0, target = "any" },
                },
            });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "no_scorable_preference");
    }

    [Fact]
    public async Task Match_rejects_an_empty_preference_list()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new { cityId = 34, preferences = Array.Empty<object>() });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "preferences_required");
    }

    [Fact]
    public async Task Match_rejects_an_out_of_range_limit()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 34,
                preferences = new[]
                {
                    new { metricKey = "population_density", weight = 1.0, target = "high" },
                },
                limit = 0,
            });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "invalid_limit");
    }

    [Fact]
    public async Task Match_returns_404_for_an_unknown_city()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 1,
                preferences = new[]
                {
                    new { metricKey = "population_density", weight = 1.0, target = "high" },
                },
            });

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "city_not_found");
    }

    [Fact]
    public async Task Match_returns_400_for_an_out_of_range_city()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 99,
                preferences = new[]
                {
                    new { metricKey = "population_density", weight = 1.0, target = "high" },
                },
            });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "invalid_city");
    }

    [Fact]
    public async Task Match_returns_503_when_the_database_is_not_configured()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseSetting("AI_ENABLED", "false")
            .UseSetting("DATABASE_CONNECTION_STRING", ""));
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 34,
                preferences = new[]
                {
                    new { metricKey = "population_density", weight = 1.0, target = "high" },
                },
            });

        await AssertProblemAsync(response, HttpStatusCode.ServiceUnavailable, "database_unavailable");
    }

    [Fact]
    public async Task Match_similar_to_a_reference_neighborhood_excludes_the_reference()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 34,
                reference = new
                {
                    neighborhoodId = long.Parse(fixture.ModaNeighborhoodId),
                },
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<MatchResponse>();
        Assert.NotNull(payload);
        var result = Assert.Single(payload.Results);
        Assert.Equal(fixture.FenerbahceNeighborhoodId, result.NeighborhoodId.ToString());
        Assert.Equal(0.75, result.Score, 10);
        Assert.Equal(1, result.Coverage, 10);
        Assert.Equal(["population_density"], result.Strengths);
    }

    [Fact]
    public async Task Match_applies_a_less_adjustment_to_the_reference_target()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 34,
                reference = new
                {
                    neighborhoodId = long.Parse(fixture.ModaNeighborhoodId),
                    adjustments = new[]
                    {
                        new { metricKey = "population_density", adjustment = "less" },
                    },
                },
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<MatchResponse>();
        Assert.NotNull(payload);
        var result = Assert.Single(payload.Results);
        Assert.Equal(0.5, result.Score, 10);
    }

    [Fact]
    public async Task Match_applies_a_more_adjustment_to_the_reference_target()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 34,
                reference = new
                {
                    neighborhoodId = long.Parse(fixture.ModaNeighborhoodId),
                    adjustments = new[]
                    {
                        new { metricKey = "population_density", adjustment = "more" },
                    },
                },
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<MatchResponse>();
        Assert.NotNull(payload);
        var result = Assert.Single(payload.Results);
        Assert.Equal(1, result.Score, 10);
    }

    [Fact]
    public async Task Match_gives_priority_to_an_explicit_criterion_over_the_reference()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 34,
                preferences = new[]
                {
                    new { metricKey = "population_density", weight = 1.0, target = "low" },
                },
                reference = new
                {
                    neighborhoodId = long.Parse(fixture.ModaNeighborhoodId),
                },
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<MatchResponse>();
        Assert.NotNull(payload);
        var result = Assert.Single(payload.Results);
        Assert.Equal(fixture.FenerbahceNeighborhoodId, result.NeighborhoodId.ToString());
        Assert.Equal(0.25, result.Score, 10);
        Assert.Equal(1, result.Coverage, 10);
    }

    [Fact]
    public async Task Match_returns_404_for_a_reference_outside_the_city()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 34,
                reference = new
                {
                    neighborhoodId = long.Parse(fixture.KizilayNeighborhoodId),
                },
            });

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "reference_not_found");
    }

    [Fact]
    public async Task Match_rejects_an_unknown_adjustment_metric()
    {
        using var client = fixture.Factory.CreateClient();
        using var response = await client.PostAsJsonAsync(
            "/api/v1/match",
            new
            {
                cityId = 34,
                reference = new
                {
                    neighborhoodId = long.Parse(fixture.ModaNeighborhoodId),
                    adjustments = new[]
                    {
                        new { metricKey = "unknown_metric", adjustment = "less" },
                    },
                },
            });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "unknown_metric");
    }

    private static async Task AssertProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode statusCode,
        string code)
    {
        Assert.Equal(statusCode, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(code, problem.Extensions["code"]?.ToString());
    }
}
