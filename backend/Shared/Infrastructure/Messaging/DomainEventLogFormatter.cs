using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using Conduit.Shared.Domain;

namespace Conduit.Shared.Infrastructure.Messaging;

/// <summary>
/// Writes a domain event for the log the way a record prints itself, but with the value of every
/// property marked <see cref="PersonalDataAttribute"/> replaced by <see cref="Mask"/>. The record's
/// own ToString would write personal data to every log sink, OpenTelemetry included, which can't
/// tell it apart afterwards because it arrives as part of the formatted message.
/// </summary>
/// <remarks>
/// Only the event's own properties are inspected. A nested value is written with its ToString, so
/// personal data must not be hidden inside one.
/// </remarks>
public static class DomainEventLogFormatter
{
    public const string Mask = "*****";

    private static readonly ConcurrentDictionary<System.Type, (PropertyInfo Property, bool IsPersonalData)[]> Properties = new();

    public static string Format(IDomainEvent domainEvent)
    {
        var type = domainEvent.GetType();
        var properties = Properties.GetOrAdd(type, static type => [.. type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetIndexParameters().Length == 0)
            .Select(property => (property, property.IsDefined(typeof(PersonalDataAttribute), inherit: true)))]);

        var values = properties.Select(entry =>
            $"{entry.Property.Name} = {(entry.IsPersonalData ? Mask : entry.Property.GetValue(domainEvent))}");

        return $"{type.Name} {{ {string.Join(", ", values)} }}";
    }
}
