namespace FoxyModa.SharedKernel;

public abstract class VersionedEntity : Entity
{
    public long Version { get; private set; } = 1;
    public DateTimeOffset? UpdatedAt { get; private set; }

    protected void MarkChanged()
    {
        Version = checked(Version + 1);
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
