using Dto.Query;
using Shared;
using Microsoft.EntityFrameworkCore;

namespace Services;

public abstract class PaginatedService<TEntity, TDto, TQuery>
    where TEntity : class
    where TDto : class
    where TQuery : PaginatedQueryDto
{
    private const int MaxPageSize = 50;

    protected abstract IQueryable<TEntity> GetBaseQuery();
    protected abstract IQueryable<TEntity> ApplyFilters(IQueryable<TEntity> query, TQuery filter);
    protected abstract IQueryable<TEntity> ApplySorting(IQueryable<TEntity> query, TQuery filter);
    protected abstract Task<TDto> MapToDtoAsync(TEntity entity);

    public async Task<PagedResult<TDto>> GetAllAsync(TQuery query)
    {
        var (page, pageSize) = NormalizePagination(query);

        var queryable = GetBaseQuery();
        queryable = ApplyFilters(queryable, query);
        queryable = ApplySorting(queryable, query);

        var totalCount = await queryable.CountAsync();
        var entities = await Paginate(queryable, page, pageSize);
        var items = await MapEntitiesToDtosAsync(entities);

        return new PagedResult<TDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    protected virtual async Task<List<TDto>> MapEntitiesToDtosAsync(List<TEntity> entities)
    {
        var items = new List<TDto>(entities.Count);
        foreach (var entity in entities)
        {
            items.Add(await MapToDtoAsync(entity));
        }

        return items;
    }

    private static (int page, int pageSize) NormalizePagination(PaginatedQueryDto query)
    {
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);
        var page = Math.Max(query.Page, 1);
        return (page, pageSize);
    }

    private static async Task<List<TEntity>> Paginate(IQueryable<TEntity> query, int page, int pageSize)
    {
        return await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }
}
