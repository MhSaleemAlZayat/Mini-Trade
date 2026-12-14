using MiniTrade.Domain.Common;

namespace MiniTrade.Domain.Entities;

/// <summary>
/// Shared base entity for business contacts (Stores and Clients).
/// </summary>
public abstract class ContactEntity : Entity<Guid>
{
    protected ContactEntity()
    {
    }

    protected ContactEntity(
        Guid id,
        string name,
        string normalizedName,
        string? phone,
        string? address,
        string? notes,
        bool isActive,
        DateTimeOffset createdAtUtc) : base(id)
    {
        Name = name;
        NormalizedName = normalizedName;
        Phone = phone;
        Address = address;
        Notes = notes;
        IsActive = isActive;
        CreatedAtUtc = createdAtUtc;
    }

    public string Name { get; protected set; } = string.Empty;
    public string NormalizedName { get; protected set; } = string.Empty;
    public string? Phone { get; protected set; }
    public string? Address { get; protected set; }
    public string? Notes { get; protected set; }
    public bool IsActive { get; protected set; }
    public DateTimeOffset CreatedAtUtc { get; protected set; }

    public Result Update(string name, string? phone, string? address, string? notes)
    {
        var validated = ValidateFields(name, phone, address, notes);
        if (validated.IsFailure) return validated.Error;

        Name = validated.Value.Name;
        NormalizedName = validated.Value.NormalizedName;
        Phone = validated.Value.Phone;
        Address = validated.Value.Address;
        Notes = validated.Value.Notes;
        return Result.Success();
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    protected static Result<ValidatedContact> ValidateFields(string name, string? phone, string? address, string? notes)
    {
        var trimmedName = name.Trim();
        if (string.IsNullOrWhiteSpace(trimmedName) || trimmedName.Length > 120)
        {
            return Error.Validation("Contacts.NameInvalid", "Contact name must be between 1 and 120 characters.");
        }

        var trimmedPhone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        if (trimmedPhone is { Length: > 40 })
        {
            return Error.Validation("Contacts.PhoneInvalid", "Phone must not exceed 40 characters.");
        }

        var trimmedAddress = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        if (trimmedAddress is { Length: > 250 })
        {
            return Error.Validation("Contacts.AddressInvalid", "Address must not exceed 250 characters.");
        }

        var trimmedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (trimmedNotes is { Length: > 500 })
        {
            return Error.Validation("Contacts.NotesInvalid", "Notes must not exceed 500 characters.");
        }

        return new ValidatedContact(trimmedName, trimmedName.ToUpperInvariant(), trimmedPhone, trimmedAddress, trimmedNotes);
    }

    protected sealed record ValidatedContact(
        string Name,
        string NormalizedName,
        string? Phone,
        string? Address,
        string? Notes);
}

/// <summary>
/// Supplier store from which raw materials or resale items are purchased.
/// </summary>
public sealed class Store : ContactEntity
{
    private Store()
    {
    }

    private Store(
        Guid id, string name, string normalizedName,
        string? phone, string? address, string? notes,
        bool isActive, DateTimeOffset createdAtUtc)
        : base(id, name, normalizedName, phone, address, notes, isActive, createdAtUtc)
    {
    }

    public static Result<Store> Create(string name, string? phone, string? address, string? notes, DateTimeOffset createdAtUtc)
    {
        var validated = ValidateFields(name, phone, address, notes);
        if (validated.IsFailure) return validated.Error;

        var v = validated.Value;
        return new Store(Guid.NewGuid(), v.Name, v.NormalizedName, v.Phone, v.Address, v.Notes, true, createdAtUtc);
    }
}

/// <summary>
/// Customer client to whom raw or manufactured products are sold.
/// </summary>
public sealed class Client : ContactEntity
{
    private Client()
    {
    }

    private Client(
        Guid id, string name, string normalizedName,
        string? phone, string? address, string? notes,
        bool isActive, DateTimeOffset createdAtUtc)
        : base(id, name, normalizedName, phone, address, notes, isActive, createdAtUtc)
    {
    }

    public static Result<Client> Create(string name, string? phone, string? address, string? notes, DateTimeOffset createdAtUtc)
    {
        var validated = ValidateFields(name, phone, address, notes);
        if (validated.IsFailure) return validated.Error;

        var v = validated.Value;
        return new Client(Guid.NewGuid(), v.Name, v.NormalizedName, v.Phone, v.Address, v.Notes, true, createdAtUtc);
    }
}
