using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Encina.Compliance.DataSubjectRights.Diagnostics;

/// <summary>
/// Provides the activity source and meter for Encina Data Subject Rights observability.
/// </summary>
/// <remarks>
/// <para>
/// Uses a dedicated <see cref="ActivitySource"/> (<c>Encina.Compliance.DataSubjectRights</c>)
/// for fine-grained trace filtering, and a dedicated <see cref="Meter"/> for metric aggregation.
/// </para>
/// <para>
/// All counters use tag-based dimensions (<c>right_type</c>, <c>outcome</c>, <c>format</c>)
/// to enable flexible dashboards without creating separate counters per outcome.
/// </para>
/// </remarks>
internal static class DataSubjectRightsDiagnostics
{
    internal const string SourceName = "Encina.Compliance.DataSubjectRights";
    internal const string SourceVersion = "1.0";

    internal static readonly ActivitySource ActivitySource = new(SourceName, SourceVersion);
    internal static readonly Meter Meter = new(SourceName, SourceVersion);

    // ---- Tag constants ----

    internal const string TagRightType = "dsr.right_type";
    internal const string TagOutcome = "dsr.outcome";
    // Note: no subject-id tag is exposed here. A data subject's own identifier must never appear
    // as a trace or metric tag (it is high-cardinality personal data); correlate via the right
    // type, request type or error code instead (#1429, following #1314).
    internal const string TagFormat = "dsr.format";
    internal const string TagFailureReason = "dsr.failure_reason";
    internal const string TagRequestType = "dsr.request_type";
    internal const string TagEnforcementMode = "dsr.enforcement_mode";
    internal const string TagRejectionReason = "dsr.rejection_reason";

    // The tenant id is an activity attribute only, never a metric tag (cardinality).
    internal const string TagTenantId = "dsr.tenant_id";

    // ---- Counters: aggregate lifecycle ----

    /// <summary>
    /// Total DSR requests submitted (new aggregate created).
    /// </summary>
    internal static readonly Counter<long> RequestsSubmittedTotal =
        Meter.CreateCounter<long>("dsr.requests.submitted.total",
            description: "Total number of data subject rights requests submitted.");

    /// <summary>
    /// Total DSR requests with identity verified.
    /// </summary>
    internal static readonly Counter<long> RequestsVerifiedTotal =
        Meter.CreateCounter<long>("dsr.requests.verified.total",
            description: "Total number of DSR requests with identity verification completed.");

    /// <summary>
    /// Total DSR requests that entered processing.
    /// </summary>
    internal static readonly Counter<long> RequestsProcessingTotal =
        Meter.CreateCounter<long>("dsr.requests.processing.total",
            description: "Total number of DSR requests that started processing.");

    /// <summary>
    /// Total DSR requests completed successfully.
    /// </summary>
    internal static readonly Counter<long> RequestsCompletedTotal =
        Meter.CreateCounter<long>("dsr.requests.completed.total",
            description: "Total number of DSR requests completed successfully.");

    /// <summary>
    /// Total DSR requests denied.
    /// </summary>
    internal static readonly Counter<long> RequestsDeniedTotal =
        Meter.CreateCounter<long>("dsr.requests.denied.total",
            description: "Total number of DSR requests denied.");

    /// <summary>
    /// Total DSR requests with deadline extended.
    /// </summary>
    internal static readonly Counter<long> RequestsExtendedTotal =
        Meter.CreateCounter<long>("dsr.requests.extended.total",
            description: "Total number of DSR requests with deadline extended.");

    /// <summary>
    /// Total DSR requests expired (compliance violation).
    /// </summary>
    internal static readonly Counter<long> RequestsExpiredTotal =
        Meter.CreateCounter<long>("dsr.requests.expired.total",
            description: "Total number of DSR requests that expired past their deadline.");

    // ---- Counters: handler operations ----

    /// <summary>
    /// Total DSR requests processed, tagged with <c>right_type</c> and <c>outcome</c>.
    /// </summary>
    internal static readonly Counter<long> RequestsTotal =
        Meter.CreateCounter<long>("dsr.requests.total",
            description: "Total number of data subject rights requests processed.");

    /// <summary>
    /// Total erasure fields erased.
    /// </summary>
    internal static readonly Counter<long> ErasureFieldsErasedTotal =
        Meter.CreateCounter<long>("dsr.erasure.fields_erased.total",
            description: "Total number of personal data fields erased.");

    /// <summary>
    /// Total erasure fields retained (legal retention or non-erasable).
    /// </summary>
    internal static readonly Counter<long> ErasureFieldsRetainedTotal =
        Meter.CreateCounter<long>("dsr.erasure.fields_retained.total",
            description: "Total number of personal data fields retained due to legal requirements.");

    /// <summary>
    /// Total portability exports, tagged with <c>format</c> and <c>outcome</c>.
    /// </summary>
    internal static readonly Counter<long> PortabilityExportsTotal =
        Meter.CreateCounter<long>("dsr.portability.exports.total",
            description: "Total number of data portability export operations.");

    /// <summary>
    /// Total processing restriction checks, tagged with <c>outcome</c>.
    /// </summary>
    internal static readonly Counter<long> RestrictionChecksTotal =
        Meter.CreateCounter<long>("dsr.restriction.checks.total",
            description: "Total number of processing restriction checks.");

    // ---- Histograms ----

    /// <summary>
    /// Duration of DSR request handling in milliseconds.
    /// </summary>
    internal static readonly Histogram<double> RequestDuration =
        Meter.CreateHistogram<double>("dsr.request.duration",
            unit: "ms",
            description: "Duration of data subject rights request handling in milliseconds.");

    /// <summary>
    /// Duration of erasure operations in milliseconds.
    /// </summary>
    internal static readonly Histogram<double> ErasureDuration =
        Meter.CreateHistogram<double>("dsr.erasure.duration",
            unit: "ms",
            description: "Duration of data erasure operations in milliseconds.");

    /// <summary>
    /// Duration of portability export operations in milliseconds.
    /// </summary>
    internal static readonly Histogram<double> PortabilityDuration =
        Meter.CreateHistogram<double>("dsr.portability.duration",
            unit: "ms",
            description: "Duration of data portability export operations in milliseconds.");

    internal const string TagRequestId = "dsr.request_id";
    internal const string TagOperation = "dsr.operation";

    // ---- Activity helpers ----

    /// <summary>
    /// Starts a new <c>DSR.AggregateCommand</c> activity for an aggregate lifecycle operation.
    /// </summary>
    /// <param name="operation">The lifecycle operation (e.g., "Submit", "Verify", "Complete").</param>
    /// <param name="requestId">The DSR request aggregate identifier, or <c>null</c> for new submissions.</param>
    /// <returns>The started activity, or <c>null</c> when no listener is attached.</returns>
    internal static Activity? StartAggregateCommand(string operation, Guid? requestId = null)
    {
        if (!ActivitySource.HasListeners())
        {
            return null;
        }

        var activity = ActivitySource.StartActivity("DSR.AggregateCommand", ActivityKind.Internal);
        activity?.SetTag(TagOperation, operation);
        if (requestId.HasValue)
        {
            activity?.SetTag(TagRequestId, requestId.Value.ToString());
        }

        return activity;
    }

    /// <summary>
    /// Starts a new <c>DSR.Request</c> activity for a data subject right operation.
    /// </summary>
    /// <param name="rightType">The type of data subject right being exercised.</param>
    /// <returns>The started activity, or <c>null</c> when no listener is attached.</returns>
    /// <remarks>
    /// The data subject's own identifier is never tagged on this activity (#1429, following
    /// #1314); the right type is the correlation dimension.
    /// </remarks>
    internal static Activity? StartDSRRequest(DataSubjectRight rightType)
    {
        if (!ActivitySource.HasListeners())
        {
            return null;
        }

        var activity = ActivitySource.StartActivity("DSR.Request", ActivityKind.Internal);
        activity?.SetTag(TagRightType, rightType.ToString());
        return activity;
    }

    /// <summary>
    /// Starts a new <c>DSR.Erasure</c> activity for a data erasure operation.
    /// </summary>
    /// <returns>The started activity, or <c>null</c> when no listener is attached.</returns>
    /// <remarks>
    /// The data subject's own identifier is never tagged on this activity (#1429, following
    /// #1314).
    /// </remarks>
    internal static Activity? StartErasure()
    {
        if (!ActivitySource.HasListeners())
        {
            return null;
        }

        return ActivitySource.StartActivity("DSR.Erasure", ActivityKind.Internal);
    }

    /// <summary>
    /// Starts a new <c>DSR.Portability.Export</c> activity for a data portability export.
    /// </summary>
    /// <param name="format">The export format requested.</param>
    /// <returns>The started activity, or <c>null</c> when no listener is attached.</returns>
    /// <remarks>
    /// The data subject's own identifier is never tagged on this activity (#1429, following
    /// #1314); the format is the correlation dimension.
    /// </remarks>
    internal static Activity? StartPortabilityExport(ExportFormat format)
    {
        if (!ActivitySource.HasListeners())
        {
            return null;
        }

        var activity = ActivitySource.StartActivity("DSR.Portability.Export", ActivityKind.Internal);
        activity?.SetTag(TagFormat, format.ToString());
        return activity;
    }

    /// <summary>
    /// Starts a new <c>DSR.Restriction.Check</c> activity for a processing restriction check.
    /// </summary>
    /// <param name="requestTypeName">The name of the request type being checked.</param>
    /// <returns>The started activity, or <c>null</c> when no listener is attached.</returns>
    internal static Activity? StartRestrictionCheck(string requestTypeName)
    {
        if (!ActivitySource.HasListeners())
        {
            return null;
        }

        var activity = ActivitySource.StartActivity("DSR.Restriction.Check", ActivityKind.Internal);
        activity?.SetTag(TagRequestType, requestTypeName);
        return activity;
    }

    /// <summary>
    /// Counts a denied request, tagged with the right type and the standardised rejection reason.
    /// </summary>
    /// <param name="reason">The rejection reason code (low-cardinality enum).</param>
    /// <param name="rightType">The right the denied request exercised.</param>
    /// <remarks>
    /// Neither the data subject, the explanation text nor the tenant is a tag (#1429).
    /// </remarks>
    internal static void RecordDenied(DSRRejectionReason reason, DataSubjectRight rightType) =>
        RequestsDeniedTotal.Add(1,
            new KeyValuePair<string, object?>(TagRightType, rightType.ToString()),
            new KeyValuePair<string, object?>(TagRejectionReason, reason.ToString()));

    /// <summary>
    /// Records a successful completion on an activity.
    /// </summary>
    /// <param name="activity">The activity to complete (may be <c>null</c>).</param>
    internal static void RecordCompleted(Activity? activity)
    {
        activity?.SetTag(TagOutcome, "completed");
        activity?.SetStatus(ActivityStatusCode.Ok);
    }

    /// <summary>
    /// Records a failure on an activity.
    /// </summary>
    /// <param name="activity">The activity to mark as failed (may be <c>null</c>).</param>
    /// <param name="reason">The failure reason.</param>
    internal static void RecordFailed(Activity? activity, string reason)
    {
        activity?.SetTag(TagOutcome, "failed");
        activity?.SetTag(TagFailureReason, reason);
        activity?.SetStatus(ActivityStatusCode.Error, reason);
    }

    /// <summary>
    /// Records a skipped outcome on an activity.
    /// </summary>
    /// <param name="activity">The activity to mark as skipped (may be <c>null</c>).</param>
    internal static void RecordSkipped(Activity? activity)
    {
        activity?.SetTag(TagOutcome, "skipped");
        activity?.SetStatus(ActivityStatusCode.Ok);
    }

    /// <summary>
    /// Records a blocked outcome on an activity (restriction enforcement).
    /// </summary>
    /// <param name="activity">The activity to mark as blocked (may be <c>null</c>).</param>
    /// <param name="reason">The status description; never the data subject's identifier or an error message.</param>
    /// <remarks>
    /// The restricted data subject's own identifier is never tagged (#1429, following #1314).
    /// </remarks>
    internal static void RecordBlocked(Activity? activity, string reason = "Processing restriction active")
    {
        activity?.SetTag(TagOutcome, "blocked");
        activity?.SetStatus(ActivityStatusCode.Error, reason);
    }

    /// <summary>
    /// Records a warned outcome on an activity (restriction in warn mode).
    /// </summary>
    /// <param name="activity">The activity to mark as warned (may be <c>null</c>).</param>
    /// <remarks>
    /// The restricted data subject's own identifier is never tagged (#1429, following #1314).
    /// </remarks>
    internal static void RecordWarned(Activity? activity)
    {
        activity?.SetTag(TagOutcome, "warned");
        activity?.SetStatus(ActivityStatusCode.Ok);
    }
}
