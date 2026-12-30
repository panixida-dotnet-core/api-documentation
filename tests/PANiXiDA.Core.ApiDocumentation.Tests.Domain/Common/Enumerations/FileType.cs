using PANiXiDA.Core.Domain.Enumerations;

namespace PANiXiDA.Core.ApiDocumentation.Tests.Domain.Common.Enumerations;

/// <summary>Exercises named enumeration values supplied by Core.Domain.</summary>
public sealed partial class FileType : Enumeration<FileType>
{
    /// <summary>Gets the first file type.</summary>
    public static readonly FileType Personal = new(1, nameof(Personal), "Personal files");

    /// <summary>Gets the second file type.</summary>
    public static readonly FileType Avatar = new(2, nameof(Avatar), "Profile picture");

    private FileType(int id, string name, string displayName) : base(id, name)
    {
        DisplayName = displayName;
    }

    /// <summary>Gets the display label.</summary>
    public string DisplayName { get; }
}
