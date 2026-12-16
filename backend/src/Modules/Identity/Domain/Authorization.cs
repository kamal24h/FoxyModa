using FoxyModa.SharedKernel;

namespace FoxyModa.Identity.Domain;

public enum AccessScope : short { Organization = 1, Own = 2, Assigned = 3 }
public enum AccessEffect : short { Allow = 1, Deny = 2 }

public sealed class OrganizationRole : Entity
{
    private OrganizationRole() { }
    public long OrganizationId { get; private set; }
    public string Code { get; private set; } = null!;

    public OrganizationRole(long organizationId, string code)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(organizationId);
        OrganizationId = organizationId;
        Code = Normalize(code, 64);
    }

    internal static string Normalize(string code, int limit)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        var value = code.Trim().ToLowerInvariant();
        if (value.Length > limit) throw new ArgumentOutOfRangeException(nameof(code));
        return value;
    }
}

public sealed class Permission : Entity
{
    private Permission() { }
    public string Code { get; private set; } = null!;
    public bool Delegable { get; private set; }
    private readonly List<PermissionScope> _scopes = [];
    public IReadOnlyCollection<PermissionScope> Scopes => _scopes.AsReadOnly();

    public Permission(string code, bool delegable, params AccessScope[] scopes)
    {
        Code = OrganizationRole.Normalize(code, 128);
        Delegable = delegable;
        if (scopes.Length == 0) throw new ArgumentException("Missing scope.");
        foreach (var scope in scopes.Distinct())
        {
            if (!Enum.IsDefined(scope)) throw new ArgumentOutOfRangeException(nameof(scopes));
            _scopes.Add(new PermissionScope(Code, scope));
        }
    }
}

public sealed class PermissionScope : Entity
{
    internal PermissionScope(string permissionCode, AccessScope scope)
        => (PermissionCode, Scope) = (permissionCode, scope);
    public string PermissionCode { get; private set; }
    public AccessScope Scope { get; private set; }
}

public sealed class RolePermission : Entity
{
    private RolePermission() { }
    public long OrganizationId { get; private set; }
    public string RoleCode { get; private set; } = null!;
    public string PermissionCode { get; private set; } = null!;
    public AccessScope Scope { get; private set; }

    public RolePermission(OrganizationRole role, Permission permission, AccessScope scope)
    {
        if (!permission.Delegable || !permission.Scopes.Any(s => s.Scope == scope))
            throw new UnauthorizedAccessException();
        OrganizationId = role.OrganizationId;
        RoleCode = role.Code;
        PermissionCode = permission.Code;
        Scope = scope;
    }
}

public sealed class PermissionOverride : Entity
{
    private PermissionOverride() { }
    public long MembershipId { get; private set; }
    public string PermissionCode { get; private set; } = null!;
    public AccessScope Scope { get; private set; }
    public AccessEffect Effect { get; private set; }
    public DateTimeOffset ValidFrom { get; private set; }
    public DateTimeOffset ValidUntil { get; private set; }
    public string Reason { get; private set; } = null!;
    public Guid GrantedBy { get; private set; }
    public Guid ApprovedBy { get; private set; }

    public PermissionOverride(OrganizationMembership membership, Permission permission, AccessScope scope,
        AccessEffect effect, DateTimeOffset from, DateTimeOffset until, string reason, Guid grantedBy, Guid approvedBy)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(membership.Id);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (!permission.Delegable || !permission.Scopes.Any(s => s.Scope == scope))
            throw new UnauthorizedAccessException();
        if (!Enum.IsDefined(effect) || until <= from || reason.Trim().Length > 500 ||
            grantedBy == Guid.Empty || approvedBy == Guid.Empty) throw new ArgumentException("Invalid override.");
        MembershipId = membership.Id;
        PermissionCode = permission.Code;
        Scope = scope;
        Effect = effect;
        ValidFrom = from.ToUniversalTime();
        ValidUntil = until.ToUniversalTime();
        Reason = reason.Trim();
        GrantedBy = grantedBy;
        ApprovedBy = approvedBy;
    }
}
