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
var user = new UserAccount();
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
OrganizationGrant[] grants = [new(1, "owner", permission), new(2, "owner", permission)];
bool Allowed(long org) => OrganizationAccess.Allows(user, org, permission, grants);
Check(Allowed(1));
Check(!Allowed(2));
Check(!Allowed(3));
Check(!OrganizationAccess.Allows(user, 1, permission, [new(2,"owner",permission)]));
Check(!OrganizationAccess.Allows(user, 1, "ordering.orders.cancel", grants));
Reject<ArgumentException>(() => user.SetActive(false, Guid.Empty));
var actor = Guid.CreateVersion7();
user.SetActive(false, actor);
Check(!Allowed(1));
user.SetActive(false, actor);
var audit = user.StatusChanges.Single();
Check(audit.ActorPublicId == actor && audit.WasActive && !audit.IsActive && audit.AccountVersion == 6 && user.Version == 6);
user.SetActive(true, actor);
Check(user.StatusChanges.Count == 2 && user.Version == 7 && Allowed(1));
Console.WriteLine($"{passed} domain and application checks passed.");
