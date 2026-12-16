using FoxyModa.Identity.Application;
using FoxyModa.Identity.Domain;
using FoxyModa.SharedKernel;

int passed = 0;
void Check(bool ok)
{
    if (!ok) throw new Exception($"Failed check {passed + 1}");
    passed++;
}
void Reject<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { Check(true); return; }
    Check(false);
}
var user = UserAccount.RegisterAfterVerification("۰۹۱۲۱۲۳۴۵۶۷", "v1");
Check(user.PublicId.Version == 7 && user.Id == 0);
var self = user.AddProfile("خودم", true);
var other = user.AddProfile("فرزند");
Check(user.Profiles.Count == 2 && self.PublicId != other.PublicId);
Reject<InvalidOperationException>(() => user.AddProfile("خودم", true));
var first = user.Join(1, "Owner");
first.Grant(" owner ");
first.Grant("manager");
var second = user.Join(2, "operator");
Check(first.Roles.Count == 2 && second.Roles.Single().Code == "operator");
Reject<InvalidOperationException>(() => user.Join(1, "staff"));
Check(new Money(123, "irr").DisplayTomans() == 12.3m);
Check(new Money(10, "EUR") + new Money(1.5m, "eur") == new Money(11.5m, "EUR"));
Reject<InvalidOperationException>(() => _ = new Money(10,"IRR") + new Money(1,"USD"));
Reject<ArgumentException>(() => new Money(0.5m, "IRR"));
Check(user.Version == 5 && user.UpdatedAt?.Offset == TimeSpan.Zero);
Check(first.Version == 3);
Reject<ArgumentOutOfRangeException>(() => first.Grant(new string('a',65)));
Reject<ArgumentOutOfRangeException>(() => user.AddProfile(new string('a',121)));
const string permission = "ordering.orders.view";
var now = DateTimeOffset.UtcNow;
var own = new ResourceFacts(1, user.PublicId);
var assigned = new ResourceFacts(1, null, user.PublicId);
bool Allowed(ResourceFacts resource, AccessScope access, params AccessRule[] rules) =>
    OrganizationAccess.Evaluate(user.PublicId, resource, [access], rules, now);
Check(Allowed(own, AccessScope.Organization));
Check(Allowed(own, AccessScope.Own));
Check(!Allowed(assigned, AccessScope.Own));
Check(Allowed(assigned, AccessScope.Assigned));
Check(!Allowed(own, AccessScope.Assigned));
var allow = new AccessRule(AccessScope.Own, AccessEffect.Allow, now, now.AddHours(1));
var deny = allow with { Effect = AccessEffect.Deny };
Check(Allowed(own, AccessScope.Assigned, allow));
Check(!Allowed(own, AccessScope.Own, deny, allow));
Check(Allowed(assigned, AccessScope.Assigned, deny));
Check(!Allowed(own, AccessScope.Assigned, allow with { Until = now }));
Check(!Allowed(own, AccessScope.Assigned, allow with { From = now.AddMinutes(1) }));
Check(!Allowed(own, (AccessScope)99));
var role = new OrganizationRole(1, " Owner ");
Check(role.Code == "owner");
var view = new Permission(permission, true, AccessScope.Own);
Reject<UnauthorizedAccessException>(() => new RolePermission(role, view, AccessScope.Organization));
Reject<UnauthorizedAccessException>(() => new RolePermission(role, new Permission(permission, false, AccessScope.Own), AccessScope.Own));
Reject<ArgumentException>(() => user.SetActive(false, Guid.Empty));
var actor = Guid.CreateVersion7();
user.SetActive(false, actor);
Check(!user.IsActive);
user.SetActive(false, actor);
var audit = user.StatusChanges.Single();
Check(audit.ActorPublicId == actor && audit.WasActive && !audit.IsActive && audit.AccountVersion == 6 && user.Version == 6);
user.SetActive(true, actor);
Check(user.StatusChanges.Count == 2 && user.Version == 7 && user.IsActive);
Check(user.Contacts.Single().NormalizedValue == "+989121234567" && user.Person == null);
Reject<ArgumentException>(() => UserAccount.RegisterAfterVerification("09121234567", ""));
Reject<ArgumentException>(() => ContactValue.Mobile("09123"));
Reject<InvalidOperationException>(() => user.AddVerifiedContact(ContactKind.Mobile,"00989121234567"));
user.AddVerifiedContact(ContactKind.Email,"staff@EXAMPLE.com");
user.AddVerifiedContact(ContactKind.Email,"office@example.com");
Check(user.Contacts.Single(c => c.Kind == ContactKind.Email && c.IsPrimary).NormalizedValue == "staff@example.com");
var person = Person.FromVerifiedIdentity(new string('a',64));
user.LinkVerifiedPerson(person);
Reject<InvalidOperationException>(() => user.LinkVerifiedPerson(person));
var work = UserAccount.ProvisionWorkforce(person);
Check(work.Person == user.Person && work.PublicId != user.PublicId);
Reject<InvalidOperationException>(() => work.Join(3,"manager"));
Reject<InvalidOperationException>(() => work.AddProfile("self"));
var clock = TimeProvider.System;
MembershipInvitation Invite() => MembershipInvitation.Issue(3, actor, ContactKind.Email,"staff@example.com",
    ["operator", "Sales", "sales"], clock.GetUtcNow().AddDays(1), clock);
var invite = Invite();
var scope = new DelegationScope(3,actor,new HashSet<string>{"operator","sales"},new HashSet<string>{permission,"other"},new HashSet<string>{permission});
Check(scope.CanDefineRole([permission]) && !scope.CanDefineRole(["other"]));
Reject<UnauthorizedAccessException>(() => (scope with {OrganizationId = 2}).RequireAllowed(invite));
Reject<UnauthorizedAccessException>(() => (scope with {AssignableRoles = new HashSet<string>{"sales"}}).RequireAllowed(invite));
scope.RequireAllowed(invite);
Reject<InvalidOperationException>(() => invite.Respond(UserAccount.RegisterAfterVerification("09120000000","v1"),true,clock));
Reject<InvalidOperationException>(() => invite.Respond(user,true,new LaterClock()));
var cancelled = Invite();
cancelled.Cancel(clock);
Reject<InvalidOperationException>(() => cancelled.Respond(user,true,clock));
var declined = Invite();
declined.Respond(user,false,clock);
Check(declined.State == InvitationState.Declined && user.Memberships.Count == 2);
invite.Respond(user,true,clock);
Check(invite.State == InvitationState.Accepted && user.Memberships.Single(m => m.OrganizationId == 3).Roles.Count == 2);
Reject<InvalidOperationException>(() => invite.Respond(user,true,clock));
Console.WriteLine($"{passed} domain and application checks passed.");

sealed class LaterClock : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow.AddDays(2);
}
