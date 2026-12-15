using System.Net.Mail;
using System.Text.RegularExpressions;
using FoxyModa.SharedKernel;

namespace FoxyModa.Identity.Domain;

public enum ContactKind : short { Mobile = 1, Email = 2 }
public enum AccountKind : short { Personal = 1, Workforce = 2 }

public static class ContactValue
{
    // National format is accepted only for Iran. Other countries require E.164.
    public static string Mobile(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var number = new string(value.Trim().Select(c => c switch
        {
            >= '۰' and <= '۹' => (char)('0' + c - '۰'),
            >= '٠' and <= '٩' => (char)('0' + c - '٠'),
            _ => c
        }).ToArray());
        if (number.StartsWith("00", StringComparison.Ordinal)) number = "+" + number[2..];
        else if (number.StartsWith("09", StringComparison.Ordinal)) number = "+98" + number[1..];
        else if (number.StartsWith("98", StringComparison.Ordinal)) number = "+" + number;
        if (!Regex.IsMatch(number, @"\A\+[1-9][0-9]{1,14}\z") ||
            (number.StartsWith("+98", StringComparison.Ordinal) && !Regex.IsMatch(number, @"\A\+989[0-9]{9}\z")))
            throw new ArgumentException("Invalid mobile format.");
        return number;
    }

    public static string Email(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var input = value.Trim();
        if (input.Length > 254 || input.Any(char.IsControl) || !MailAddress.TryCreate(input, out var address)
            || address.Address != input) throw new ArgumentException("Invalid email.");
        return address.User + "@" + address.Host.ToLowerInvariant();
    }
}

public sealed class UserContact : Entity
{
    private UserContact() { }
    internal UserContact(ContactKind kind, string normalized, bool primary)
    {
        Kind = kind;
        NormalizedValue = normalized;
        IsPrimary = primary;
        VerifiedAt = DateTimeOffset.UtcNow;
    }
    public ContactKind Kind { get; private set; }
    public string NormalizedValue { get; private set; } = null!;
    public bool IsPrimary { get; private set; }
    public DateTimeOffset VerifiedAt { get; private set; }
}

public sealed class Person : Entity
{
    private Person() { }
    // Server-generated keyed fingerprint of verified issuer, document type and identifier.
    public static Person FromVerifiedIdentity(string fingerprint)
    {
        if (fingerprint is null || !Regex.IsMatch(fingerprint, "\\A[0-9a-f]{64}\\z"))
            throw new ArgumentException("Expected a keyed identity fingerprint.");
        return new Person { IdentityFingerprint = fingerprint };
    }
    public string IdentityFingerprint { get; private set; } = null!;
}
