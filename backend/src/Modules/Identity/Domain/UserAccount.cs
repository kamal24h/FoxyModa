using FoxyModa.SharedKernel;

namespace FoxyModa.Identity.Domain;

public sealed class UserAccount : VersionedEntity
{
    private UserAccount() { }
    public AccountKind Kind { get; private set; }
    public long? PersonId { get; private set; }
    public Person? Person { get; private set; }
    public DateTimeOffset? TermsAcceptedAt { get; private set; }
    public string? TermsVersion { get; private set; }
    private readonly List<UserContact> _contacts = [];
    public IReadOnlyCollection<UserContact> Contacts => _contacts.AsReadOnly();

    // Invoke only after successful, purpose-bound proof and explicit acceptance.
    public static UserAccount RegisterAfterVerification(string mobile, string acceptedTermsVersion)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(acceptedTermsVersion);
        if (acceptedTermsVersion.Length > 64) throw new ArgumentOutOfRangeException(nameof(acceptedTermsVersion));
        var user = new UserAccount { Kind = AccountKind.Personal, TermsVersion = acceptedTermsVersion.Trim(),
            TermsAcceptedAt = DateTimeOffset.UtcNow };
        user._contacts.Add(new UserContact(ContactKind.Mobile, ContactValue.Mobile(mobile), true));
        return user;
    }

    public static UserAccount ProvisionWorkforce(Person person) => new()
    {
        Kind = AccountKind.Workforce, Person = person ?? throw new ArgumentNullException(nameof(person))
    };

    public void LinkVerifiedPerson(Person person)
    {
        ArgumentNullException.ThrowIfNull(person);
        if (PersonId != null || Person != null || Kind != AccountKind.Personal) throw new InvalidOperationException("Identity already linked.");
        Person = person;
        MarkChanged();
    }

    public void AddVerifiedContact(ContactKind kind, string value)
    {
        if (!IsActive) throw new InvalidOperationException("Inactive account.");
        var normalized = kind switch
        {
            ContactKind.Mobile => ContactValue.Mobile(value),
            ContactKind.Email => ContactValue.Email(value),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        if (_contacts.Any(x => x.Kind == kind && x.NormalizedValue == normalized))
            throw new InvalidOperationException("Duplicate contact.");
        _contacts.Add(new UserContact(kind, normalized, !_contacts.Any(c => c.Kind == kind)));
        MarkChanged();
    }

    private void RequireActivePersonal()
    {
        if (!IsActive || Kind != AccountKind.Personal) throw new InvalidOperationException("Active personal account required.");
    }

    public bool IsActive { get; private set; } = true;
    private readonly List<AccountStatusChange> _statusChanges = [];
    public IReadOnlyCollection<AccountStatusChange> StatusChanges => _statusChanges.AsReadOnly();

    public void SetActive(bool active, Guid actorPublicId)
    {
        if (actorPublicId == Guid.Empty) throw new ArgumentException("Actor required.", nameof(actorPublicId));
        if (active == IsActive) return;
        MarkChanged();
        _statusChanges.Add(new AccountStatusChange(actorPublicId, IsActive, active, Version));
        IsActive = active;
    }
    private readonly List<WearerProfile> _profiles = [];
    private readonly List<OrganizationMembership> _memberships = [];
    public IReadOnlyCollection<WearerProfile> Profiles => _profiles.AsReadOnly();
    public IReadOnlyCollection<OrganizationMembership> Memberships => _memberships.AsReadOnly();

    public WearerProfile AddProfile(string label, bool isSelf = false)
    {
        RequireActivePersonal();
        if (isSelf && _profiles.Any(x => x.IsSelf))
            throw new InvalidOperationException("Account already has a self profile.");
        var profile = new WearerProfile(label, isSelf);
        MarkChanged();
        _profiles.Add(profile);
        return profile;
    }

    public void RenameProfile(Guid profileId, string label)
    {
        RequireActivePersonal();
        var profile = _profiles.Single(p => p.PublicId == profileId);
        profile.Rename(label);
        MarkChanged();
    }

    public OrganizationMembership Join(long organizationId, string role)
    {
        RequireActivePersonal();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(organizationId);
        if (_memberships.Any(m => m.OrganizationId == organizationId))
            throw new InvalidOperationException("Already a member.");
        var membership = new OrganizationMembership(organizationId);
        membership.Grant(role);
        MarkChanged();
        _memberships.Add(membership);
        return membership;
    }
}

public sealed class WearerProfile : Entity
{
    internal WearerProfile(string label, bool isSelf)
    {
        Label = ValidateLabel(label);
        IsSelf = isSelf;
    }
    internal void Rename(string label) => Label = ValidateLabel(label);
    private static string ValidateLabel(string label)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        var value = label.Trim();
        if (value.Length > 120 || value.Any(char.IsControl)) throw new ArgumentOutOfRangeException(nameof(label));
        return value;
    }
    public string Label { get; private set; }
    public bool IsSelf { get; private set; }
}

public sealed class OrganizationMembership : VersionedEntity
{
    internal OrganizationMembership(long organizationId) => OrganizationId = organizationId;
    public long OrganizationId { get; private set; }
    private readonly List<RoleAssignment> _roles = [];
    public IReadOnlyCollection<RoleAssignment> Roles => _roles.AsReadOnly();

    public void Grant(string role)
    {
        var code = OrganizationRole.Normalize(role, 64);
        if (_roles.Any(r => r.Code == code)) return;
        MarkChanged();
        _roles.Add(new RoleAssignment(OrganizationId, code));
    }
}

public sealed class RoleAssignment : Entity
{
    internal RoleAssignment(long organizationId, string code) => (OrganizationId, Code) = (organizationId, code);
    public long OrganizationId { get; private set; }
    public string Code { get; private set; }
}
