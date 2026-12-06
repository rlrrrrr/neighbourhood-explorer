using NeighbourhoodExplorer.Etl.Aliases;
using NeighbourhoodExplorer.Etl.Greenery;
using NeighbourhoodExplorer.Etl.Housing;
using NeighbourhoodExplorer.Etl.Ibb;
using NeighbourhoodExplorer.Etl.Infrastructure;
using NeighbourhoodExplorer.Etl.Osm;
using NeighbourhoodExplorer.Etl.Pipelines;
using NeighbourhoodExplorer.Etl.Transport;
using Npgsql;

namespace NeighbourhoodExplorer.Etl;

public sealed record EtlCompositionRootOptions(
    NpgsqlDataSource DataSource,
    IEtlConsole Console,
    TimeProvider TimeProvider,
    string ConnectionString,
    HttpClient HttpClient,
    string? TuikApiKey);

public static class EtlCompositionRoot
{
    public static IReadOnlyDictionary<PipelineId, IEtlPipeline> CreatePipelines(
        EtlCompositionRootOptions options)
    {
        var target = OsmDatabaseTarget.FromConnectionString(options.ConnectionString);
        var toolRunner = new ProcessExternalToolRunner();
        var ibbAliases = NeighborhoodAliasTable.Load(Path.Combine(
            AppContext.BaseDirectory,
            "Ibb",
            "Aliases",
            "ibb-neighborhood-aliases.json"));
        var endeksaAliases = NeighborhoodAliasTable.Load(Path.Combine(
            AppContext.BaseDirectory,
            "Housing",
            "Aliases",
            "endeksa-neighborhood-aliases.json"));

        return new Dictionary<PipelineId, IEtlPipeline>
        {
            [PipelineId.OsmAdminBoundaries] = new OsmAdministrativeAreasPipeline(
                options.DataSource,
                target,
                toolRunner,
                options.Console,
                options.TimeProvider),
            [PipelineId.IbbBuildings2017] = new IbbBuildingsPipeline(
                options.DataSource,
                options.Console,
                options.TimeProvider,
                new IbbNeighborhoodMatcher(ibbAliases)),
            [PipelineId.TuikAdnks] = new TuikAdnksPipeline(
                options.DataSource,
                options.Console,
                options.TimeProvider,
                options.HttpClient,
                options.TuikApiKey),
            [PipelineId.WorldPopIstanbul2025] = new WorldPopPipeline(
                options.DataSource,
                target,
                toolRunner,
                options.Console,
                options.TimeProvider),
            [PipelineId.OsmUrbanFeatures] = new OsmUrbanFeaturesPipeline(
                options.DataSource,
                target,
                toolRunner,
                options.Console,
                options.TimeProvider),
            [PipelineId.WorldCoverGreenery] = new WorldCoverGreeneryPipeline(
                options.DataSource,
                target,
                toolRunner,
                options.Console,
                options.TimeProvider),
            [PipelineId.IbbTransport] = new IbbTransportPipeline(
                options.DataSource,
                options.Console,
                options.TimeProvider),
            [PipelineId.EndeksaHousingPrices] = new HousingPricePipeline(
                options.DataSource,
                options.Console,
                options.TimeProvider,
                endeksaAliases),
        };
    }
}
