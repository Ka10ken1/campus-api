using CampusApi.Api.Common.Security;
using CampusApi.Data.Enums.ServiceTiers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace CampusApi.Api.Features.ServiceTiers.Limits;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public class ServiceTierLimitAttribute(FeatureEnum feature, string? valueProperty = null) : Attribute, IFilterFactory
{
    public bool IsReusable => true;

    public IFilterMetadata CreateInstance(IServiceProvider serviceProvider) => new ServiceTierLimitFilter(feature, valueProperty);
}

public class ServiceTierLimitFilter(FeatureEnum feature, string? valueProperty) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var services = context.HttpContext.RequestServices;
        var serviceTierLimits = services.GetRequiredService<IServiceTierLimits>();
        var userId = services.GetRequiredService<ICurrentUser>().UserId;
        var cancellationToken = context.HttpContext.RequestAborted;

        var limit = await serviceTierLimits.GetLimitAsync(userId, feature, cancellationToken);

        if (limit.Kind != FeatureKindEnum.Quota)
        {
            await serviceTierLimits.EnsureAllowedAsync(userId, feature, ReadValue(context), cancellationToken);

            await next();

            return;
        }

        var usageId = await serviceTierLimits.ConsumeAsync(userId, feature, cancellationToken);

        var executed = await next();

        var failed = (executed.Exception is not null && !executed.ExceptionHandled)
            || executed.Result is IStatusCodeActionResult { StatusCode: >= StatusCodes.Status400BadRequest };

        if (failed)
        {
            await serviceTierLimits.ReleaseAsync(usageId, CancellationToken.None);
        }
    }

    private long? ReadValue(ActionExecutingContext context)
    {
        if (valueProperty is null)
        {
            return null;
        }

        foreach (var argument in context.ActionArguments.Values)
        {
            var property = argument?.GetType().GetProperty(valueProperty);

            if (property is not null)
            {
                return Convert.ToInt64(property.GetValue(argument));
            }
        }

        throw new InvalidOperationException($"No action argument has a '{valueProperty}' property for feature '{feature}'.");
    }
}
