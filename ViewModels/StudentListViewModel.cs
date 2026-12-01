using StudentHub.Models;

namespace StudentHub.ViewModels;

public sealed class StudentListViewModel
{
    public IReadOnlyList<Student> Students { get; init; } = [];
    public string SearchString { get; init; } = string.Empty;
    public int CurrentPage { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages { get; init; }
    public bool HasPreviousPage => CurrentPage > 1;
    public bool HasNextPage => CurrentPage < TotalPages;
    public int FirstItemNumber => TotalCount == 0 ? 0 : ((CurrentPage - 1) * PageSize) + 1;
    public int LastItemNumber => Math.Min(CurrentPage * PageSize, TotalCount);
}
