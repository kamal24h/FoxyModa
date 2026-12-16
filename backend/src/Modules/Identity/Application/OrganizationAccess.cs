using FoxyModa.Identity.Domain;

namespace FoxyModa.Identity.Application;

// Derive these facts from the protected resource on the server, never the request body.
public sealed record ResourceFacts(long OrganizationId, Guid? OwnerAccount = null, Guid? AssignedAccount = null);
public sealed record AccessRule(AccessScope Scope, AccessEffect Effect, DateTimeOffset From, DateTimeOffset Until);

public static class OrganizationAccess
{
    // Inputs are for ONE active membership and ONE platform-allowed permission.
    public static bool Evaluate(Guid actor, ResourceFacts target, IEnumerable<AccessScope> roles,
        IEnumerable<AccessRule> exceptions, DateTimeOffset now)
    {
        if (actor == Guid.Empty || target.OrganizationId <= 0) return false;
        bool Applies(AccessScope scope) => scope switch
        {
            AccessScope.Organization => true,
            AccessScope.Own => target.OwnerAccount == actor,
            AccessScope.Assigned => target.AssignedAccount == actor,
            _ => false
        };
        bool allowed = roles.Any(Applies);
        foreach (var rule in exceptions)
        {
            if (now < rule.From || now >= rule.Until || !Applies(rule.Scope)) continue;
            if (rule.Effect != AccessEffect.Allow) return false;
            allowed = true;
        }
        return allowed;
    }
}
