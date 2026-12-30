using PANiXiDA.Core.Domain.Enumerations;

namespace PANiXiDA.Core.ApiDocumentation.Tests.Domain.Common.Enumerations;

/// <summary>Exercises values without a display name.</summary>
public sealed partial class FileStatus : Enumeration<FileStatus>
{
    /// <summary>Gets the ready status.</summary>
    public static readonly FileStatus Ready = new(7, nameof(Ready));

    private FileStatus(int id, string name) : base(id, name)
    {
    }
}
