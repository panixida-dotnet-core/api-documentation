namespace PANiXiDA.Core.ApiDocumentation.Enumerations;

/// <summary>Describes a named domain enumeration and its ordered values.</summary>
public sealed class ApiEnumeration
{
    /// <summary>Creates an immutable snapshot of an enumeration.</summary>
    /// <param name="name">The enumeration type name.</param>
    /// <param name="values">The documented values in domain order.</param>
    public ApiEnumeration(string name, IEnumerable<ApiEnumerationValue> values)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(values);
        Name = name;
        Values = Array.AsReadOnly(values.ToArray());
        if (Values.Any(value => value is null))
        {
            throw new ArgumentException("Enumeration values must not contain null.", nameof(values));
        }
    }

    /// <summary>Gets the enumeration type name.</summary>
    public string Name { get; }

    /// <summary>Gets the values in domain order.</summary>
    public IReadOnlyList<ApiEnumerationValue> Values { get; }
}
