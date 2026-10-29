namespace CampusApi.Api.Common.Paging;

public record PagedResponse<T>
{
    public required List<T> Items { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }
    public required bool HasMore { get; init; }
}
