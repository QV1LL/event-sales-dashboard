using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EventSalesDashboard.Infrastructure.Persistence.Converters;

public sealed class UtcDateTimeOffsetConverter() : ValueConverter<DateTimeOffset, DateTimeOffset>(
    v => v.ToUniversalTime(),
    v => v.ToUniversalTime());


