using CampusApi.Data.Enums.Auth;

namespace CampusApi.Api.Features.Auth.Dtos;

public record ExternalLoginRequest(AuthProviderEnum Provider, string IdToken);
