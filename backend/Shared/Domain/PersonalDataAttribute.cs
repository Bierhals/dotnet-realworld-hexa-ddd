using System;

namespace Conduit.Shared.Domain;

/// <summary>
/// Marks a property of a domain event that holds personal data, such as an email address. Logging
/// masks its value. Pseudonymous identifiers like a username or an id are not personal data in
/// this sense and stay unmarked.
/// </summary>
[AttributeUsage(AttributeTargets.Property, Inherited = true)]
public sealed class PersonalDataAttribute : Attribute;
