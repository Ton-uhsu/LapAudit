using LapAudit.Contracts;

namespace LapAudit.Core;

/// <summary>
/// One unit of inspection work. Implementations must never throw for a machine-level
/// limitation: a missing sensor is reported as <see cref="ResultStatus.NotSupported"/> or
/// <see cref="ResultStatus.Error"/> with a reason code, never as a fabricated value.
/// </summary>
public interface IScanModule
{
    /// <summary>Stable module identifier; usually a <see cref="TestIds"/> constant.</summary>
    string ModuleId { get; }

    /// <summary>Requirement this module traces back to, e.g. "FR-015".</summary>
    string RequirementId { get; }

    RequiredPrivilege RequiredPrivilege { get; }

    /// <summary>
    /// Cheap probe that answers "can this module produce a meaningful result here?".
    /// Runs before <see cref="ScanAsync"/> so the wizard can skip modules up front.
    /// </summary>
    Task<CapabilityRecord> DetectCapabilityAsync(CancellationToken cancellationToken);

    Task<InspectionResult> ScanAsync(CancellationToken cancellationToken);
}
