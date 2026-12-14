using MiniTrade.Domain.Common;
using MiniTrade.Domain.Enums;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Domain.Entities;

/// <summary>
/// Immutable double-entry financial ledger entry. Every TransactionGroupId must balance (Sum Debit == Sum Credit).
/// </summary>
public sealed class LedgerEntry : Entity<Guid>
{
    private LedgerEntry()
    {
    }

    private LedgerEntry(
        Guid id,
        Guid transactionGroupId,
        DateTimeOffset occurredAtUtc,
        LedgerEntryType entryType,
        string referenceType,
        Guid referenceId,
        LedgerAccount account,
        Money debitAmount,
        Money creditAmount,
        string description,
        Guid createdByUserId) : base(id)
    {
        TransactionGroupId = transactionGroupId;
        OccurredAtUtc = occurredAtUtc;
        EntryType = entryType;
        ReferenceType = referenceType;
        ReferenceId = referenceId;
        Account = account;
        DebitAmount = debitAmount;
        CreditAmount = creditAmount;
        Description = description;
        CreatedByUserId = createdByUserId;
    }

    public Guid TransactionGroupId { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public LedgerEntryType EntryType { get; private set; }
    public string ReferenceType { get; private set; } = string.Empty;
    public Guid ReferenceId { get; private set; }
    public LedgerAccount Account { get; private set; }
    public Money DebitAmount { get; private set; }
    public Money CreditAmount { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public Guid CreatedByUserId { get; private set; }

    public static LedgerEntry Debit(
        Guid groupId,
        DateTimeOffset occurredAtUtc,
        LedgerEntryType entryType,
        string referenceType,
        Guid referenceId,
        LedgerAccount account,
        Money amount,
        string description,
        Guid createdByUserId)
    {
        return new LedgerEntry(
            Guid.NewGuid(),
            groupId,
            occurredAtUtc,
            entryType,
            referenceType,
            referenceId,
            account,
            amount,
            Money.Zero,
            description,
            createdByUserId);
    }

    public static LedgerEntry Credit(
        Guid groupId,
        DateTimeOffset occurredAtUtc,
        LedgerEntryType entryType,
        string referenceType,
        Guid referenceId,
        LedgerAccount account,
        Money amount,
        string description,
        Guid createdByUserId)
    {
        return new LedgerEntry(
            Guid.NewGuid(),
            groupId,
            occurredAtUtc,
            entryType,
            referenceType,
            referenceId,
            account,
            Money.Zero,
            amount,
            description,
            createdByUserId);
    }

    public static Result ValidateBalanced(IReadOnlyCollection<LedgerEntry> entries)
    {
        if (entries.Count == 0)
        {
            return Error.Validation("Ledger.EmptyEntries", "Transaction must produce at least one ledger entry.");
        }

        long totalDebit = 0;
        long totalCredit = 0;
        foreach (var entry in entries)
        {
            if (entry.DebitAmount.IsNegative || entry.CreditAmount.IsNegative)
            {
                return Error.Validation("Ledger.NegativeEntry", "Ledger debit and credit amounts cannot be negative.");
            }

            totalDebit = checked(totalDebit + entry.DebitAmount.MinorUnits);
            totalCredit = checked(totalCredit + entry.CreditAmount.MinorUnits);
        }

        if (totalDebit != totalCredit)
        {
            return Error.Validation(
                "Ledger.Unbalanced",
                $"Ledger entries are unbalanced. Debit: {Money.FromMinorUnits(totalDebit)}, Credit: {Money.FromMinorUnits(totalCredit)}.");
        }

        return Result.Success();
    }
}
