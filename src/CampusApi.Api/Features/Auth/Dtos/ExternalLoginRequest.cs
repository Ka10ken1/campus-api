using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Auth.Dtos;

public record ExternalLoginRequest(AuthProvider Provider, string IdToken);
