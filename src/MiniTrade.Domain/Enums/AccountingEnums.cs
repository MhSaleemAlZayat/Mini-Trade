namespace MiniTrade.Domain.Enums;

public enum LedgerEntryType
{
    Purchase = 0,
    Sale = 1,
    PaymentOut = 2,
    PaymentIn = 3,
    Assembly = 4,
    Adjustment = 5
}

public enum LedgerAccount
{
    Cash = 0,
    AccountsPayable = 1,
    AccountsReceivable = 2,
    Inventory = 3,
    SalesRevenue = 4,
    COGS = 5,
    TaxInput = 6,
    TaxOutput = 7,
    ManufacturingOffset = 8
}

public enum PaymentStatus
{
    Unpaid = 0,
    Partial = 1,
    Paid = 2
}

public enum PaymentDirection
{
    ToStore = 0,
    FromClient = 1
}

public enum PaymentMethod
{
    Cash = 0,
    Bank = 1
}
