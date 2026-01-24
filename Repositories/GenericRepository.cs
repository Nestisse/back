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


}
