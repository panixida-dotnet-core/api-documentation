namespace PANiXiDA.Core.ApiDocumentation.Enumerations;

/// <summary>Describes a domain enumeration value independently of its transport.</summary>
public sealed class ApiEnumerationValue
{
    /// <summary>Creates the documentation for one value.</summary>
    /// <param name="id">The stable domain identifier.</param>
    /// <param name="name">The domain value name.</param>
    /// <param name="displayName">The optional display label supplied by the domain.</param>
    public ApiEnumerationValue(int id, string name, string? displayName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Id = id;
        Name = name;
        DisplayName = displayName;
    }

    /// <summary>Gets the stable domain identifier.</summary>
    public int Id { get; }

    /// <summary>Gets the domain value name.</summary>
    public string Name { get; }

    /// <summary>Gets the optional display label.</summary>
    public string? DisplayName { get; }
}
