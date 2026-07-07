namespace RedondoMvcapp.Models;

public interface IPaginatedList
{
    int PageIndex { get; }

    int TotalPages { get; }

    int TotalCount { get; }

    int Count { get; }

    bool HasPreviousPage { get; }

    bool HasNextPage { get; }
}
