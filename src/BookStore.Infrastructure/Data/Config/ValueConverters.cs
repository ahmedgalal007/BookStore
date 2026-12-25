using Ardalis.SmartEnum;
using BookStore.Core.CurrencyAggregate;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BookStore.Infrastructure.Data.Config;

/// <summary>Stores a status or type as its number.</summary>
internal class SmartEnumConverter<TEnum>() : ValueConverter<TEnum, int>(
  value => value.Value,
  value => SmartEnum<TEnum>.FromValue(value))
  where TEnum : SmartEnum<TEnum>;

/// <summary>Stores a currency as its ISO code.</summary>
internal class CurrencyCodeConverter() : ValueConverter<Currency, string>(
  currency => currency.Name,
  code => Currency.FromName(code, false));

/// <summary>SQL Server and SQLite return times without a kind, and all times in the database are UTC.</summary>
internal class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
  time => time,
  time => DateTime.SpecifyKind(time, DateTimeKind.Utc));
