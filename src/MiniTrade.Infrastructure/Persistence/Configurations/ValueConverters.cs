using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using MiniTrade.Domain.ValueObjects;

namespace MiniTrade.Infrastructure.Persistence.Configurations;

internal sealed class MoneyToMinorUnitsConverter() : ValueConverter<Money, long>(
    money => money.MinorUnits,
    minorUnits => Money.FromMinorUnits(minorUnits));

internal sealed class UtcTicksConverter() : ValueConverter<DateTimeOffset, long>(
    value => value.UtcTicks,
    ticks => new DateTimeOffset(ticks, TimeSpan.Zero));
