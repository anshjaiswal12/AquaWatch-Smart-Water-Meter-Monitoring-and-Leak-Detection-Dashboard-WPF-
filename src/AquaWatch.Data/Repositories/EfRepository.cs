using AquaWatch.Core.Repositories;
using AquaWatch.Data.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AquaWatch.Data.Repositories;

/// <summary>
/// Shared CRUD for the EF Core repositories. Each call creates its own short-lived context from
/// <see cref="IDbContextFactory{TContext}"/>. A single long-lived DbContext in a WPF app causes stale data and threading bugs.
/// </summary>
public abstract class EfRepository<TEntity>(IDbContextFactory<AquaWatchDbContext> contextFactory) : IRepository<TEntity>
    where TEntity : class
{
    /// <summary>Factory used to create one context per operation.</summary>
    protected IDbContextFactory<AquaWatchDbContext> ContextFactory { get; } = contextFactory;

    /// <inheritdoc />
    public virtual async Task<TEntity?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Set<TEntity>().AsNoTracking().FirstOrDefaultAsync(e => EF.Property<int>(e, "Id") == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<TEntity> AddAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        db.Set<TEntity>().Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return entity;
    }

    /// <inheritdoc />
    public async Task UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        db.Set<TEntity>().Update(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await ContextFactory.CreateDbContextAsync(cancellationToken);
        var deleted = await db.Set<TEntity>()
            .Where(e => EF.Property<int>(e, "Id") == id)
            .ExecuteDeleteAsync(cancellationToken);
        return deleted > 0;
    }
}
