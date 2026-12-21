namespace OutletIQ.Domain.Enums;

/// <summary>Roles in increasing order of power. The numeric order is used for "at least" checks.</summary>
public enum Role
{
    Cashier = 1,
    OutletManager = 2,
    AreaManager = 3,
    Admin = 4
}

public enum PaymentMode
{
    Cash = 1,
    Upi = 2,
    Card = 3
}

public enum BillStatus
{
    Completed = 1,
    Voided = 2
}

public enum DayCloseStatus
{
    Balanced = 1,
    Mismatch = 2
}

public enum StockMovementType
{
    StockIn = 1,
    Sale = 2,
    SaleReversal = 3,
    Adjustment = 4
}
