namespace CampusApi.Api.Common.Indexes;

public interface IIndex
{
    string Name { get; }

    Task RefreshAsync(CancellationToken cancellationToken);

    void Reset();
}
