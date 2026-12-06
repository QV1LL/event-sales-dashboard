using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EventSalesDashboard.Infrastructure.Persistence.Converters;

public sealed class NullableUtcDateTimeOffsetConverter() : ValueConverter<DateTimeOffset?, DateTimeOffset?>(
    v => v.HasValue ? v.Value.ToUniversalTime() : null,
    v => v.HasValue ? v.Value.ToUniversalTime() : null);
