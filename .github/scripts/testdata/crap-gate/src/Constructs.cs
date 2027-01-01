// Fixture for crap-measure.cs --self-test (#4692): one member per construct row and member kind of the
// counting rule in .github/scripts/shared/source-complexity.cs, each with the number the counter must
// give. A comment of the form "// expect: <n> [key=<n>]..." sits on the line above a member's
// declaration line (the line of its name, accessor keyword or `=>`). The first number is the union
// profile: every disputed row counts 1 and lambdas are separate units. The keys give the other
// profiles where they differ: folded (lambdas and local functions added to their member), nowhen,
// noandor, nocatch, perstatement (stacked case labels count once per switch section), nist (D3 option
// N) and sonar (D3 option P: constant labels and every arm, patterns 1, when and catch 0). A trailing
// "// expect-lambda: <n> [key=<n>]..." scores the lambda that starts on that line. Every member unit
// must carry an expectation, so a new construct cannot be added without its number.
#pragma warning disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CrapGateFixture.Constructs;

public abstract class ConstructsBase
{
    // expect: 1
    protected ConstructsBase(int seed)
    {
    }
}

// expect: 2
public class PrimaryCtor(int? seed) : ConstructsBase(seed ?? 0);

public class Constructs : ConstructsBase
{
    // expect: 3
    private readonly int _fromInit = Environment.GetEnvironmentVariable("X")?.Length ?? 0;

    // expect: 2
    private static readonly string Shared = Environment.MachineName ?? "";

    private int _value;
    private EventHandler? _handler;

    // expect: 2
    public Constructs(int? seed)
        : base(seed ?? 0)
    {
    }

    // expect: 2
    public Constructs()
        : this(null)
    {
        if (_value > 0) _value = 0;
    }

    // expect: 2
    ~Constructs()
    {
        if (_value > 0) _value = 0;
    }

    // expect: 3
    public int If(bool a, bool b)
    {
        if (a) return 1;
        else if (b) return 2;
        else return 3;
    }

    // expect: 6
    public async Task Loops(int[] xs, IAsyncEnumerable<int> ys)
    {
        var i = 0;
        while (i < 1) i++;
        do { i++; } while (i < 2);
        for (var j = 0; j < 1; j++) { }
        foreach (var x in xs) { }
        await foreach (var y in ys) { }
    }

    // expect: 2 sonar=1
    public void DeconstructingLoop(Dictionary<int, int> pairs)
    {
        foreach (var (key, value) in pairs) { }
    }

    // expect: 2
    public int Conditional(bool a) => a ? 1 : 0;

    // expect: 3
    public bool ShortCircuit(bool a, bool b, bool c) => a && b || c;

    // expect: 1
    public bool FullyEvaluated(bool a, bool b, bool c) => a & b | c;

    // expect: 2
    public string Coalesce(string? s) => s ?? "";

    // expect: 2
    public string CoalesceAssign(string? s)
    {
        s ??= "";
        return s;
    }

    // expect: 4
    public int? NullConditional(string? s, int[]? arr, Constructs? other)
    {
        other?._value = 1;
        var first = arr?[0];
        return s?.Length;
    }

    // expect: 4 perstatement=3 nist=3 sonar=3
    public int CaseLabels(object o)
    {
        switch (o)
        {
            case 1:
            case 2:
                return 1;
            case string { Length: > 3 }:
                return 2;
            default:
                return 0;
        }
    }

    // expect: 2
    public int DefaultAddsNothing(int x)
    {
        switch (x)
        {
            case 1:
                return 1;
            default:
                return 0;
        }
    }

    // expect: 3
    public int GotoCase(int x)
    {
        switch (x)
        {
            case 1:
                goto case 2;
            case 2:
                return 2;
            default:
                return 0;
        }
    }

    // expect: 3 sonar=4
    public string Arms(int x) => x switch
    {
        1 => "one",
        2 => "two",
        _ => "many",
    };

    // expect: 2 sonar=3
    public int CatchAllArm(int x) => x switch
    {
        1 => 1,
        var y => y,
    };

    // expect: 3 nowhen=2 sonar=3
    public int WhenOnArm(int x) => x switch
    {
        > 0 when x < 10 => 1,
        _ => 0,
    };

    // expect: 2 nowhen=1 sonar=3
    public int GuardedDiscardArm(int x) => x switch
    {
        _ when x > 0 => 1,
        _ => 0,
    };

    // expect: 3 nowhen=2 sonar=1
    public int WhenOnLabel(object o)
    {
        switch (o)
        {
            case int n when n > 5:
                return 1;
            default:
                return 0;
        }
    }

    // expect: 3 noandor=1 nist=1
    public bool AndOrPatterns(int x) => x is > 0 and < 10 or 20;

    // expect: 1
    public bool PlainPatterns(object o, int[] xs)
    {
        var a = o is string;
        var b = o is not null;
        var c = o is string { Length: > 0 };
        var d = xs is [1, ..];
        return a;
    }

    // expect: 3 nocatch=1 nist=1 sonar=1
    public int Catches()
    {
        try
        {
            return int.Parse("1");
        }
        catch (FormatException)
        {
            return 1;
        }
        catch
        {
            return 2;
        }
    }

    // expect: 3 nocatch=2 nist=2 sonar=1
    public int CatchFilter(string s)
    {
        try
        {
            return int.Parse(s);
        }
        catch (Exception e) when (e is FormatException)
        {
            return 0;
        }
    }

    // expect: 1
    public void NoSourceDecision(object gate, IDisposable d)
    {
        try
        {
            lock (gate)
            {
            }
        }
        finally
        {
            using (d)
            {
            }
        }
    }

    // expect: 1
    public int Jumps()
    {
        goto done;
    done:
        throw new InvalidOperationException();
    }

    // expect: 3
    public void BreakContinue(bool a)
    {
        while (true)
        {
            if (a) continue;
            break;
        }
    }

    // expect: 1
    public IEnumerable<int> Yields()
    {
        yield return 1;
        yield break;
    }

    // expect: 1
    public async Task Awaits()
    {
        await Task.Yield();
        await Task.Delay(1);
    }

    // expect: 2
    public IEnumerable<int> Query(int[] xs) =>
        from x in xs
        where x > 0 && x < 9
        select x;

    // expect: 1 folded=2
    public Func<int, int> WithLambda() =>
        x => x > 0 ? x : 0; // expect-lambda: 2

    // expect: 1 folded=2
    public Func<int, int> WithAnonymousMethod() =>
        delegate (int x) { return x > 0 ? x : 0; }; // expect-lambda: 2

    // expect: 1 folded=3
    public Func<int, Func<int, int>> NestedLambdas() =>
        x => // expect-lambda: 1 folded=3
            y => x > y && y > 0 ? x : y; // expect-lambda: 3

    // expect: 2 folded=3
    public int WithLocalFunction(int x)
    {
        return x > 0 ? Local() : 0;

        // expect: 2
        int Local() => x > 1 ? 1 : 2;
    }

    public int Property
    {
        // expect: 2
        get { return _value > 0 ? _value : 0; }

        // expect: 2
        set { if (value > 0) _value = value; }
    }

    // expect: 2
    public int ExpressionProperty => _value > 0 ? 1 : 0;

    public int Auto
    {
        // expect: 1
        get;

        // expect: 1
        init;
    }

    // expect: 2
    public string Named
    {
        // expect: 1
        get;
    } = Environment.UserName ?? "";

    public int this[int i]
    {
        // expect: 2
        get => i > 0 ? i : 0;
    }

    public event EventHandler? Changed
    {
        // expect: 2
        add { _handler = value ?? _handler; }

        // expect: 1
        remove { _handler -= value; }
    }

    // expect: 2
    public static Constructs operator +(Constructs a, Constructs b) => a._value > b._value ? a : b;

    // expect: 2
    public static implicit operator int(Constructs c) => c._value > 0 ? 1 : 0;
}

public static class ConstructsExtensions
{
    extension(int v)
    {
        // expect: 2
        public int Half => v > 0 ? v / 2 : 0;
    }
}
