using System.Diagnostics.CodeAnalysis;

namespace CampusApi.Api.Common.Exceptions;

public class EntityNotFoundException(string message) : CampusException(ErrorCode.EntityNotFound, message)
{
    public static void ThrowIfNull<TType, TKey>([NotNull] TType? entity, string entityName, TKey id)
    {
        if (entity is null)
        {
            Throw(entityName, id);
        }
    }

    [DoesNotReturn]
    public static void Throw<TKey>(string entityName, TKey id)
    {
        throw new EntityNotFoundException($"{entityName} with id={id} not found");
    }
}
