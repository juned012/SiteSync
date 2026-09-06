using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Services;

namespace SiteSync.API.Authorization;

/// <summary>
/// Level-2 Authorization Action Filter: Enforces that the user's company subscription
/// plan includes the required platform feature module.
/// Level-1 role permission check runs before this via [Authorize(Policy = ...)].
/// Super Admin has global oversight and bypasses subscription feature checks.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public class RequireFeatureAttribute : Attribute, IAsyncActionFilter
{
    public string FeatureKey { get; }

    public RequireFeatureAttribute(string featureKey)
    {
        FeatureKey = featureKey ?? throw new ArgumentNullException(nameof(featureKey));
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // Public/AllowAnonymous endpoints (e.g. file streaming/download) bypass organization subscription checks
        if (context.ActionDescriptor.EndpointMetadata.OfType<Microsoft.AspNetCore.Authorization.IAllowAnonymous>().Any())
        {
            await next();
            return;
        }

        var currentUser = context.HttpContext.RequestServices.GetRequiredService<ICurrentUserService>();

        // Super Admin platform owner bypasses company subscription gating
        if (currentUser.IsSuperAdmin)
        {
            await next();
            return;
        }

        var orgId = currentUser.OrgId;
        if (!orgId.HasValue || orgId.Value <= 0)
        {
            context.Result = new ObjectResult(new
            {
                success = false,
                code = "NO_ORGANIZATION_CONTEXT",
                message = "Access denied. User does not belong to a valid contractor organization."
            })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
            return;
        }

        var enforcement = context.HttpContext.RequestServices.GetRequiredService<ISubscriptionEnforcementService>();
        var sub = await enforcement.GetActiveOrLatestSubscriptionAsync(orgId.Value);

        if (sub == null)
        {
            context.Result = new ObjectResult(new
            {
                success = false,
                code = "NO_SUBSCRIPTION",
                feature = FeatureKey,
                message = "Your company does not have an active subscription. Please contact your company Admin to subscribe.",
                upgradeRequired = true
            })
            {
                StatusCode = StatusCodes.Status402PaymentRequired
            };
            return;
        }

        // 1. Check if the plan includes this feature
        if (!enforcement.PlanHasFeature(sub, FeatureKey))
        {
            var planName = sub.PlanDisplayName ?? sub.PlanName ?? "current plan";
            context.Result = new ObjectResult(new
            {
                success = false,
                code = "FEATURE_NOT_INCLUDED",
                feature = FeatureKey,
                plan = planName,
                message = $"The '{FeatureKey}' module is not included in your organization's {planName} plan. Upgrade your subscription to unlock this feature.",
                upgradeRequired = true
            })
            {
                StatusCode = StatusCodes.Status402PaymentRequired
            };
            return;
        }

        // 2. Feature IS included in the plan, but check subscription lifecycle status
        var isMutatingMethod = !HttpMethods.IsGet(context.HttpContext.Request.Method) &&
                               !HttpMethods.IsHead(context.HttpContext.Request.Method) &&
                               !HttpMethods.IsOptions(context.HttpContext.Request.Method);

        var effectiveStatus = sub.EffectiveStatus;

        if (string.Equals(effectiveStatus, AppConstants.SubscriptionStatus.Suspended, StringComparison.OrdinalIgnoreCase))
        {
            if (isMutatingMethod)
            {
                context.Result = new ObjectResult(new
                {
                    success = false,
                    code = "SUBSCRIPTION_SUSPENDED",
                    status = effectiveStatus,
                    message = "Your company's subscription is suspended. Operational resource modifications are locked. Please contact support.",
                    upgradeRequired = false
                })
                {
                    StatusCode = StatusCodes.Status402PaymentRequired
                };
                return;
            }
        }
        else if (string.Equals(effectiveStatus, AppConstants.SubscriptionStatus.Expired, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(effectiveStatus, AppConstants.SubscriptionStatus.Cancelled, StringComparison.OrdinalIgnoreCase))
        {
            if (isMutatingMethod)
            {
                context.Result = new ObjectResult(new
                {
                    success = false,
                    code = "SUBSCRIPTION_EXPIRED",
                    status = effectiveStatus,
                    message = "Your company's subscription has expired. Creating or editing resources is locked in read-only mode. Please renew your plan.",
                    upgradeRequired = true
                })
                {
                    StatusCode = StatusCodes.Status402PaymentRequired
                };
                return;
            }
        }

        // Entitlement checks passed! Proceed to action.
        await next();
    }
}
