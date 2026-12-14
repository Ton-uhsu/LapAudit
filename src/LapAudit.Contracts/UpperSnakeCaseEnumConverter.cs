using System.Text.Json;
using System.Text.Json.Serialization;

namespace LapAudit.Contracts;

/// <summary>
/// Emits enum members in the uppercase snake case used by the report contract
/// (<c>PASS</c>, <c>NOT_TESTED</c>, <c>PASS_WITH_ISSUES</c>) instead of PascalCase.
/// </summary>
public sealed class UpperSnakeCaseEnumConverter<TEnum> : JsonStringEnumConverter<TEnum>
    where TEnum : struct, Enum
{
    public UpperSnakeCaseEnumConverter()
        : base(JsonNamingPolicy.SnakeCaseUpper)
    {
    }
}
