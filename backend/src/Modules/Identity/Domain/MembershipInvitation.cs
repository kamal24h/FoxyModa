using FoxyModa.SharedKernel;

namespace FoxyModa.Identity.Domain;

public enum InvitationState : short { Pending = 1, Accepted = 2, Declined = 3, Cancelled = 4 }

public sealed class MembershipInvitation : VersionedEntity
{
    private MembershipInvitation() { }
    public long OrganizationId { get; private set; }
    public Guid InviterId { get; private set; }
    public ContactKind Kind { get; private set; }
    public string Recipient { get; private set; } = null!;
    private string[] _roles = [];
    public IReadOnlyList<string> Roles => Array.AsReadOnly(_roles);
    public InvitationState State { get; private set; } = InvitationState.Pending;
    public DateTimeOffset ExpiresAt { get; private set; }
    public Guid? RespondentId { get; private set; }

    public static MembershipInvitation Issue(long organizationId, Guid inviter, ContactKind kind, string recipient,
        IEnumerable<string> roles, DateTimeOffset expiresAt, TimeProvider clock)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(organizationId);
        if (inviter == Guid.Empty || expiresAt <= clock.GetUtcNow()) throw new ArgumentException("Invalid invitation.");
        var codes = roles.Select(r => r.Trim().ToLowerInvariant()).Distinct().ToArray();
        if (codes.Length == 0 || codes.Any(c => c.Length is 0 or > 64)) throw new ArgumentException("Invalid roles.");
        return new MembershipInvitation { OrganizationId = organizationId, InviterId = inviter, Kind = kind,
            Recipient = kind switch { ContactKind.Mobile => ContactValue.Mobile(recipient),
                ContactKind.Email => ContactValue.Email(recipient), _ => throw new ArgumentOutOfRangeException(nameof(kind)) },
            _roles = codes, ExpiresAt = expiresAt.ToUniversalTime() };
    }

    private void CheckPending(TimeProvider clock)
    {
        if (State != InvitationState.Pending || ExpiresAt <= clock.GetUtcNow())
            throw new InvalidOperationException("Invitation unavailable.");
    }
    public void Cancel(TimeProvider clock)
    {
        CheckPending(clock);
        State = InvitationState.Cancelled;
        MarkChanged();
    }
    public void Respond(UserAccount user, bool accept, TimeProvider clock)
    {
        CheckPending(clock);
        if (!user.IsActive || user.Kind != AccountKind.Personal ||
            !user.Contacts.Any(c => c.Kind == Kind && c.NormalizedValue == Recipient))
            throw new InvalidOperationException("Recipient mismatch.");
        if (accept)
        {
            var member = user.Join(OrganizationId, _roles[0]);
            foreach (var code in _roles.Skip(1)) member.Grant(code);
        }
        RespondentId = user.PublicId;
        State = accept ? InvitationState.Accepted : InvitationState.Declined;
        MarkChanged();
    }
}
