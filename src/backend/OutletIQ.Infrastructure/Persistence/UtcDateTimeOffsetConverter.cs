using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace OutletIQ.Infrastructure.Persistence;

/// <summary>
/// PostgreSQL "timestamptz" stores an instant in UTC, and Npgsql refuses DateTimeOffset values
/// with a non-zero offset (e.g. +05:30 from an Indian POS device). Converting every value to
/// UTC on the way in keeps the instant exactly the same and avoids that runtime error.
/// </summary>
internal sealed class UtcDateTimeOffsetConverter() : ValueConverter<DateTimeOffset, DateTimeOffset>(
    v => v.ToUniversalTime(),
    v => v);
