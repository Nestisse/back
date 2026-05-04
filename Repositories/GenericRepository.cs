using System;
using Microsoft.EntityFrameworkCore;
namespace Repositories;

public abstract class GenericRepository<TEntity> where TEntity : class
{
    protected DbContext Context { get; private set; }
    protected DbSet<TEntity> Set { get; private set; }


    protected GenericRepository(DbContext context)
    {
        Context = context;
        Set = Context.Set<TEntity>();
    }

    // Méthode générique à utiliser dans les classes filles
    public virtual async Task<TEntity> Insert(TEntity entity)
    {
        await Set.AddAsync(entity);
        await Context.SaveChangesAsync();
        return entity;
    }

    public virtual async Task AddRangeAsync(IEnumerable<TEntity> entities)
    {
        await Set.AddRangeAsync(entities);
        await Context.SaveChangesAsync();
    }

}
