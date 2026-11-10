namespace CampusApi.IntegrationTests.Infrastructure;

public record TestUser(Guid Id, string DisplayName, HttpClient Client, string RefreshToken);
