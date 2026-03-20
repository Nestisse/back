
namespace Shared;

public interface IMatcher<TQuery> where TQuery : class
{
    Task<int?> FindBestMatch(TQuery query);

}
