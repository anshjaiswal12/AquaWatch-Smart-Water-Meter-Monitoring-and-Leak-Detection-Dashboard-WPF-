namespace AquaWatch.Core.Repositories;

/// <summary>
/// Common persistence operations for one aggregate type. The Repository pattern hides EF Core from callers,
/// so services and view models depend on this abstraction rather than on <c>DbContext</c>.
/// </summary>
/// <typeparam name="TEntity">Entity type the repository manages.</typeparam>
public interface IRepository<TEntity> where TEntity : class
{
    /// <summary>Finds one entity by primary key, or returns null when it does not exist.</summary>
    Task<TEntity?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Inserts a new entity, saves it, and returns it with its generated key.</summary>
    Task<TEntity> AddAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>Saves changes to an existing entity.</summary>
    Task UpdateAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>Deletes the entity with the given key. Returns false when no such entity exists.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
