using Encina.Compliance.CrossBorderTransfer.Diagnostics;

namespace Encina.GuardTests.Compliance.CrossBorderTransfer;

/// <summary>
/// Guard tests for <see cref="CrossBorderTransferDiagnostics"/>: its record methods take a nullable
/// activity (null when nothing listens), and passing null must be a valid call.
/// </summary>
public sealed class CrossBorderTransferDiagnosticsGuardTests
{
    [Fact]
    public void RecordPassed_NullActivity_DoesNotThrow()
        => Should.NotThrow(() => CrossBorderTransferDiagnostics.RecordPassed(null, "basis"));

    [Fact]
    public void RecordBlocked_NullActivity_DoesNotThrow()
        => Should.NotThrow(() => CrossBorderTransferDiagnostics.RecordBlocked(null, "reason"));

    [Fact]
    public void RecordWarned_NullActivity_DoesNotThrow()
        => Should.NotThrow(() => CrossBorderTransferDiagnostics.RecordWarned(null, "reason"));

    [Fact]
    public void RecordSkipped_NullActivity_DoesNotThrow()
        => Should.NotThrow(() => CrossBorderTransferDiagnostics.RecordSkipped(null));
}
