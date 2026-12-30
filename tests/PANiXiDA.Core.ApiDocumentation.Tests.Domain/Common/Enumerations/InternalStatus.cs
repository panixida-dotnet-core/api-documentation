using PANiXiDA.Core.Domain.Enumerations;

namespace PANiXiDA.Core.ApiDocumentation.Tests.Domain.Common.Enumerations;

internal sealed partial class InternalStatus : Enumeration<InternalStatus>
{
    public static readonly InternalStatus Hidden = new();

    private InternalStatus() : base(1, nameof(Hidden))
    {
    }
}
