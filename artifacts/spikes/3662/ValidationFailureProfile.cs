using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;

namespace RopUnions.Spike;

/// <summary>
/// Validation-failure profile of ADR-064 (open point 1, issue #4228): a validation request evaluates
/// <see cref="Rules"/> property rules, each a non-inlined call that returns the carrier; every failing rule's
/// error is collected, and a failed request returns one aggregate error. (B2) <see cref="RefResult{T}"/> with the
/// <see cref="EncinaErrorRef"/> class is measured against (B1) <see cref="BoxResult{T}"/> with the
/// <see cref="EncinaError"/> struct.
/// </summary>
/// <remarks>
/// Scenarios, each for 1, 5 and 10 rules:
/// <list type="bullet">
/// <item><description>Success: every rule passes; nothing is collected.</description></item>
/// <item><description>FreshErrors: every rule fails with a freshly created error whose message carries request
/// data (the property name), and the aggregate error is fresh too: N + 1 fresh errors per request.</description></item>
/// <item><description>PreallocatedErrors: every rule fails with a static error instance and the aggregate is static:
/// 0 fresh errors per request.</description></item>
/// </list>
/// The message strings and the error list cost the same in both layouts, except that B1's list holds 40-byte
/// structs and B2's list holds 8-byte references; both are part of a realistic request and are kept.
/// </remarks>
[MemoryDiagnoser]
[CategoriesColumn]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory, BenchmarkLogicalGroupRule.ByParams)]
public class ValidationFailureProfile
{
    private static readonly string[] PropertyNames =
    [
        "CustomerId", "Email", "Name", "Street", "City", "PostalCode", "Country", "Phone", "Quantity", "Total",
    ];

    // Preallocated instances: constant code and message, no request data (ADR-064 preallocation rule).
    private static readonly EncinaError B1RuleError = EncinaError.New("validation.required: a required property is missing");
    private static readonly EncinaError B1Aggregate = EncinaError.New("validation.failed: the request is invalid");
    private static readonly EncinaErrorRef B2RuleError = EncinaErrorRef.New("validation.required: a required property is missing");
    private static readonly EncinaErrorRef B2Aggregate = EncinaErrorRef.New("validation.failed: the request is invalid");

    private int _seed = 41;

    // Sinks keep the collected lists observable, so the JIT cannot drop them.
    private List<EncinaError>? _b1Sink;
    private List<EncinaErrorRef>? _b2Sink;

    /// <summary>Number of property rules evaluated per request.</summary>
    [Params(1, 5, 10)]
    public int Rules { get; set; }

    // ---------------- rules (one per property) ----------------
    // mode: 0 = pass, 1 = fail with a fresh error, 2 = fail with a preallocated error.

    [MethodImpl(MethodImplOptions.NoInlining)]
    private BoxResult<int> RuleB1(int index, int mode) => mode switch
    {
        0 => new BoxResult<int>(_seed + index),
        1 => new BoxResult<int>(EncinaError.New(string.Concat("'", PropertyNames[index], "' is required"))),
        _ => new BoxResult<int>(B1RuleError),
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private RefResult<int> RuleB2(int index, int mode) => mode switch
    {
        0 => new RefResult<int>(_seed + index),
        1 => new RefResult<int>(EncinaErrorRef.New(string.Concat("'", PropertyNames[index], "' is required"))),
        _ => new RefResult<int>(B2RuleError),
    };

    // ---------------- requests ----------------

    [MethodImpl(MethodImplOptions.NoInlining)]
    private BoxResult<int> ValidateB1(int mode)
    {
        List<EncinaError>? errors = null;
        var passed = 0;
        for (var i = 0; i < Rules; i++)
        {
            switch (RuleB1(i, mode))
            {
                case int:
                    passed++;
                    break;
                case EncinaError e:
                    (errors ??= new List<EncinaError>(Rules)).Add(e);
                    break;
            }
        }

        if (errors is null)
        {
            return new BoxResult<int>(passed);
        }

        _b1Sink = errors;
        return new BoxResult<int>(mode == 1
            ? EncinaError.New(string.Concat("validation.failed: ", errors.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), " rule(s)"))
            : B1Aggregate);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private RefResult<int> ValidateB2(int mode)
    {
        List<EncinaErrorRef>? errors = null;
        var passed = 0;
        for (var i = 0; i < Rules; i++)
        {
            switch (RuleB2(i, mode))
            {
                case int:
                    passed++;
                    break;
                case EncinaErrorRef e:
                    (errors ??= new List<EncinaErrorRef>(Rules)).Add(e);
                    break;
            }
        }

        if (errors is null)
        {
            return new RefResult<int>(passed);
        }

        _b2Sink = errors;
        return new RefResult<int>(mode == 1
            ? EncinaErrorRef.New(string.Concat("validation.failed: ", errors.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), " rule(s)"))
            : B2Aggregate);
    }

    // ---------------- success path ----------------

    [Benchmark(Baseline = true), BenchmarkCategory("Success")]
    public int B1_Success() => ValidateB1(0) switch { int v => v, EncinaError e => -e.Message.Length };

    [Benchmark, BenchmarkCategory("Success")]
    public int B2_Success() => ValidateB2(0) switch { int v => v, EncinaErrorRef e => -e.Message.Length };

    // ---------------- every rule fails with a fresh error ----------------

    [Benchmark(Baseline = true), BenchmarkCategory("FreshErrors")]
    public int B1_FreshErrors() => ValidateB1(1) switch { int v => v, EncinaError e => -e.Message.Length } + (_b1Sink?.Count ?? 0);

    [Benchmark, BenchmarkCategory("FreshErrors")]
    public int B2_FreshErrors() => ValidateB2(1) switch { int v => v, EncinaErrorRef e => -e.Message.Length } + (_b2Sink?.Count ?? 0);

    // ---------------- every rule fails with a preallocated error ----------------

    [Benchmark(Baseline = true), BenchmarkCategory("PreallocatedErrors")]
    public int B1_PreallocatedErrors() => ValidateB1(2) switch { int v => v, EncinaError e => -e.Message.Length } + (_b1Sink?.Count ?? 0);

    [Benchmark, BenchmarkCategory("PreallocatedErrors")]
    public int B2_PreallocatedErrors() => ValidateB2(2) switch { int v => v, EncinaErrorRef e => -e.Message.Length } + (_b2Sink?.Count ?? 0);
}
