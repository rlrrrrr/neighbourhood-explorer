namespace NeighbourhoodExplorer.Api.Features.Accounts;

public interface ITargetCatalog
{
    Task<FavoriteTarget?> FindAsync(FavoriteTargetKey key, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<FavoriteTargetKey, FavoriteTarget>> FindManyAsync(
        IReadOnlyList<FavoriteTargetKey> keys,
        CancellationToken cancellationToken);
}
