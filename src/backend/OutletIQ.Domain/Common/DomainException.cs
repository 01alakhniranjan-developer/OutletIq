namespace OutletIQ.Domain.Common;

/// <summary>
/// Thrown when a business rule inside the domain is broken
/// (for example voiding a bill that is already voided).
/// The API turns it into a 409 Conflict response.
/// </summary>
public sealed class DomainException(string message) : Exception(message);
