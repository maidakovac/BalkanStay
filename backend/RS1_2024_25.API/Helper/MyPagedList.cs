using Microsoft.EntityFrameworkCore;

namespace RS1_2024_25.API.Helper;

public class MyPagedList<T>
{
    public T[] DataItems { get; set; }
    
    private MyPagedList(T[] items, int totalCount, int pageNumber, int pageSize)
    {
        TotalCount = totalCount;
        CurrentPage = pageNumber;
        PageSize = pageSize;
        TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        DataItems = items;
    }

    public MyPagedList()
    {
        DataItems = Array.Empty<T>();
        TotalCount = 0;
        CurrentPage = 1;
        PageSize = 20;
        TotalPages = 0;
    }

    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public bool HasPrevious => CurrentPage > 1;
    public bool HasNext => CurrentPage < TotalPages;

    public static async Task<MyPagedList<T>> CreateAsync(IQueryable<T> source, MyPagedRequest pagingRequest, CancellationToken cancellationToken)
    {
        var totalCount = await source.CountAsync();
        var items = await source.Skip((pagingRequest.PageNumber - 1) * pagingRequest.PageSize).Take(pagingRequest.PageSize).ToArrayAsync(cancellationToken);
        
        return new MyPagedList<T>(items, totalCount, pagingRequest.PageNumber, pagingRequest.PageSize);
    }
}
public class MyPagedRequest
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}