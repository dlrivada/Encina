// Fixture for crap-measure.cs --self-test (#4692): every shape of compiler-made Cobertura method names
// that the mapper must send back to a source member. Mapping.cobertura.xml beside it holds the method
// entries coverlet wrote for a real build of this file; the "map:" lines at the end list the unit each
// of them must reach. Adding a member here means rebuilding that file (see the comment at its top).
#pragma warning disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CrapGateFixture.Mapping;

public interface IRunner<T>
{
    Task<int> RunAsync(T value);

    int Run(T value);

    int Value { get; }
}

public abstract class MappingBase(int seed)
{
    protected int Seed { get; } = seed;
}

public partial class Mapping(int seed) : MappingBase(seed > 0 ? seed : 0), IRunner<string>
{
    private static readonly Func<int, int> StaticLambdaField = x => x > 0 ? x : -x;
    private readonly int _offset = seed * 2;
    private int _count;
    private EventHandler? _changed;

    static Mapping()
    {
        Shared = StaticLambdaField(3);
    }

    public Mapping()
        : this(1)
    {
        _count = _offset;
    }

    public static int Shared { get; set; }

    public int Count
    {
        get => _count;
        init => _count = value;
    }

    public int this[int index]
    {
        get
        {
            return index > 0 ? _count : 0;
        }

        set
        {
            _count = value;
        }
    }

    public event EventHandler? Changed
    {
        add
        {
            _changed += value;
        }

        remove
        {
            _changed -= value;
        }
    }

    public int Plain(int x)
    {
        if (x > 0)
            return 1;
        return 0;
    }

    public int Plain(string s) => s.Length;

    public T Generic<T>(T value) => value;

    public async Task<T> GenericAsync<T>(T value)
    {
        await Task.Yield();
        return value;
    }

    public async Task<int> WorkAsync(int x)
    {
        await Task.Yield();
        return x + 1;
    }

    public IEnumerable<int> Iterate(int n)
    {
        for (var i = 0; i < n; i++)
            yield return i;
    }

    public async IAsyncEnumerable<int> StreamAsync(int n)
    {
        for (var i = 0; i < n; i++)
        {
            await Task.Yield();
            yield return i;
        }
    }

    public Func<int, int> Capturing(int k)
    {
        return x => x + k;
    }

    public Func<int, int> StaticLambda() => x => x * 2;

    public Func<int, int> ThisLambda() => x => x + _count;

    public Func<int, int> TwoOnOneLine(int k)
    {
        Func<int, int> a = x => x + k, b = y => y - k;
        return z => a(b(z));
    }

    public Func<Task<int>> AsyncLambda(int k) => async () =>
    {
        await Task.Yield();
        return k;
    };

    public int WithLocal(int x)
    {
        return Local(x) + 1;

        static int Local(int y) => y > 0 ? y : 0;
    }

    public int WithCapturingLocal(int x)
    {
        int Local() => x * 2;
        return Local();
    }

    public async Task<int> WithAsyncLocal(int x)
    {
        return await LocalAsync();

        async Task<int> LocalAsync()
        {
            await Task.Yield();
            return x;
        }
    }

    public int LambdaInLocal(int x)
    {
        int Local()
        {
            Func<int, int> f = y => y + x;
            return f(1);
        }

        return Local();
    }

    public int LocalInLambda(int x)
    {
        Func<int, int> f = y =>
        {
            int Inner(int z) => z + y;
            return Inner(x);
        };
        return f(1);
    }

    int IRunner<string>.Run(string value) => value.Length;

    async Task<int> IRunner<string>.RunAsync(string value)
    {
        await Task.Yield();
        return value.Length;
    }

    int IRunner<string>.Value => _count;

    public int PropertyWithLambda => Enumerable.Range(0, 3).Count(i => i > _count);

    public static Mapping operator +(Mapping a, Mapping b) => new(a._count + b._count);

    public static implicit operator int(Mapping m) => m._count;

    ~Mapping()
    {
        _count = 0;
    }

    public sealed class Nested
    {
        public int Deep(int x) => x switch
        {
            0 => 1,
            _ => 2,
        };
    }
}

public partial class Mapping
{
    private readonly List<int> _items = [1, 2];

    public int FromSecondPart() => _items.Count;
}

public record MappingRecord(int A, string B)
{
    public int Sum() => A + B.Length;
}

public static class MappingExtensions
{
    extension(int value)
    {
        public int Doubled => value * 2;

        public int Twice() => value + value;
    }
}

// coverlet keeps a lambda as its own method only when a state machine holds it; in an ordinary method
// its lines are folded into that method (as in Mapping above).
public sealed class AsyncHost
{
    private readonly int _bias = 1;

    public async Task<int> StaticLambdaAsync(IEnumerable<int> xs)
    {
        await Task.Yield();
        return xs.Count(x => x > 0);
    }

    public async Task<int> CapturingLambdaAsync(IEnumerable<int> xs, int k)
    {
        await Task.Yield();
        return xs.Count(x => x > k);
    }

    public async Task<int> ThisLambdaAsync(IEnumerable<int> xs)
    {
        await Task.Yield();
        return xs.Count(x => x > _bias);
    }

    public async Task<int> TwoLambdasOneLineAsync(IEnumerable<int> xs)
    {
        await Task.Yield();
        return xs.Count(x => x > 0) + xs.Count(y => y < 0);
    }

    public async Task<int> MultiLineLambdaAsync(IEnumerable<int> xs)
    {
        await Task.Yield();
        return xs.Count(x =>
        {
            var positive = x > 0;
            return positive;
        });
    }

    public async Task<int> AsyncLambdaInAsync(int k)
    {
        Func<Task<int>> f = async () =>
        {
            await Task.Yield();
            return k > 0 ? k : 0;
        };
        return await f();
    }

    public async Task<int> LocalInAsync(int k)
    {
        await Task.Yield();
        return Local(k);

        static int Local(int v) => v > 0 ? v : 0;
    }

    public IEnumerable<int> IteratorWithLambda(IEnumerable<int> xs)
    {
        foreach (var x in xs.Where(v => v > 0))
            yield return x;
    }

    public async Task<int> NestedLambdaAsync(IEnumerable<IEnumerable<int>> xss)
    {
        await Task.Yield();
        return xss.Sum(xs => xs.Count(x => x > 0));
    }

    public async Task<int> QueryInAsync(IEnumerable<int> xs)
    {
        await Task.Yield();
        return (from x in xs
                where x > 0
                select x * 2).Sum();
    }

    public async Task<int> AsyncLambdaArgumentAsync(int k)
    {
        return await Run(async () =>
        {
            await Task.Yield();
            return k;
        }).ConfigureAwait(false);
    }

    private static Task<int> Run(Func<Task<int>> f) => f();
}

// Expected mapping, one line per Cobertura method of Mapping.cobertura.xml (class without the
// CrapGateFixture.Mapping. prefix). A unit is "Type.Member@declaration line"; a lambda is named by the
// line and column where it starts. Several units on one line mean the tie rule: each receives the line.
// map: MappingBase::get_Seed() -> MappingBase.get_Seed@24
// map: MappingBase::.ctor(System.Int32) -> MappingBase.primary .ctor@22
// map: Mapping::get_Shared() -> Mapping.get_Shared@45
// map: Mapping::get_Count() -> Mapping.get_Count@49
// map: Mapping::set_Count(System.Int32) -> Mapping.set_Count@50
// map: Mapping::get_Item(System.Int32) -> Mapping.get_Item@55
// map: Mapping::set_Item(System.Int32,System.Int32) -> Mapping.set_Item@60
// map: Mapping::add_Changed(System.EventHandler) -> Mapping.add_Changed@68
// map: Mapping::remove_Changed(System.EventHandler) -> Mapping.remove_Changed@73
// map: Mapping::Plain(System.Int32) -> Mapping.Plain@79
// map: Mapping::Plain(System.String) -> Mapping.Plain@86
// map: Mapping::Generic(T) -> Mapping.Generic@88
// map: Mapping::Capturing(System.Int32) -> Mapping.Capturing@117, Mapping.Capturing/lambda@119:16
// map: Mapping::StaticLambda() -> Mapping.StaticLambda@122, Mapping.StaticLambda/lambda@122:45
// map: Mapping::ThisLambda() -> Mapping.ThisLambda@124, Mapping.ThisLambda/lambda@124:43
// map: Mapping::TwoOnOneLine(System.Int32) -> Mapping.TwoOnOneLine@126, Mapping.TwoOnOneLine/lambda@128:28, Mapping.TwoOnOneLine/lambda@128:44, Mapping.TwoOnOneLine/lambda@129:16
// map: Mapping::AsyncLambda(System.Int32) -> Mapping.AsyncLambda@132, Mapping.AsyncLambda/lambda@132:50
// map: Mapping::WithLocal(System.Int32) -> Mapping.WithLocal@138
// map: Mapping::WithCapturingLocal(System.Int32) -> Mapping.WithCapturingLocal@145
// map: Mapping::LambdaInLocal(System.Int32) -> Mapping.LambdaInLocal@162
// map: Mapping::LocalInLambda(System.Int32) -> Mapping.LocalInLambda@173, Mapping.LocalInLambda/lambda@175:28, Mapping.LocalInLambda/lambda@175:28/Inner@177
// map: Mapping::CrapGateFixture.Mapping.IRunner<System.String>.Run(System.String) -> Mapping.Run@183
// map: Mapping::CrapGateFixture.Mapping.IRunner<System.String>.get_Value() -> Mapping.get_Value@191
// map: Mapping::get_PropertyWithLambda() -> Mapping.get_PropertyWithLambda@193, Mapping.get_PropertyWithLambda/lambda@193:67
// map: Mapping::op_Addition(CrapGateFixture.Mapping.Mapping,CrapGateFixture.Mapping.Mapping) -> Mapping.operator +@195
// map: Mapping::op_Implicit(CrapGateFixture.Mapping.Mapping) -> Mapping.implicit operator int@197
// map: Mapping::Finalize() -> Mapping.Finalize@199
// map: Mapping::FromSecondPart() -> Mapping.FromSecondPart@218
// map: Mapping::<WithLocal>g__Local|32_0(System.Int32) -> Mapping.WithLocal/Local@142
// map: Mapping::<WithCapturingLocal>g__Local|33_0(CrapGateFixture.Mapping.Mapping/<>c__DisplayClass33_0&) -> Mapping.WithCapturingLocal/Local@147
// map: Mapping::.ctor(System.Int32) -> Mapping.primary .ctor@27, Mapping..ctor init _offset@30, Mapping..ctor init _items@216
// map: Mapping::.cctor() -> Mapping..cctor init StaticLambdaField@29, Mapping..cctor init StaticLambdaField/lambda@29:64, Mapping..cctor@34
// map: Mapping::.ctor() -> Mapping..ctor@39
// map: Mapping/Nested::Deep(System.Int32) -> Mapping.Nested.Deep@206
// map: Mapping/<>c__DisplayClass34_0/<<WithAsyncLocal>g__LocalAsync|0>d::MoveNext() -> Mapping.WithAsyncLocal/LocalAsync@155
// map: Mapping/<>c__DisplayClass35_0::<LambdaInLocal>g__Local|0() -> Mapping.LambdaInLocal/Local@164, Mapping.LambdaInLocal/Local/lambda@166:32
// map: Mapping/<CrapGateFixture-Mapping-IRunner<System-String>-RunAsync>d__38::MoveNext() -> Mapping.RunAsync@185
// map: Mapping/<GenericAsync>d__23`1::MoveNext() -> Mapping.GenericAsync@90
// map: Mapping/<Iterate>d__25::MoveNext() -> Mapping.Iterate@102
// map: Mapping/<StreamAsync>d__26::MoveNext() -> Mapping.StreamAsync@108
// map: Mapping/<WithAsyncLocal>d__34::MoveNext() -> Mapping.WithAsyncLocal@151
// map: Mapping/<WorkAsync>d__24::MoveNext() -> Mapping.WorkAsync@96
// map: MappingRecord::get_A() -> MappingRecord.get_A@221
// map: MappingRecord::Sum() -> MappingRecord.Sum@223
// map: MappingExtensions::get_Doubled(System.Int32) -> MappingExtensions.get_Doubled@230
// map: MappingExtensions::Twice(System.Int32) -> MappingExtensions.Twice@232
// map: AsyncHost::<ThisLambdaAsync>b__3_0(System.Int32) -> AsyncHost.ThisLambdaAsync/lambda@257:25
// map: AsyncHost::<LocalInAsync>g__Local|7_0(System.Int32) -> AsyncHost.LocalInAsync/Local@291
// map: AsyncHost::.ctor() -> AsyncHost..ctor init _bias@240
// map: AsyncHost/<>c::<StaticLambdaAsync>b__1_0(System.Int32) -> AsyncHost.StaticLambdaAsync/lambda@245:25
// map: AsyncHost/<>c::<TwoLambdasOneLineAsync>b__4_0(System.Int32) -> AsyncHost.TwoLambdasOneLineAsync/lambda@263:25, AsyncHost.TwoLambdasOneLineAsync/lambda@263:48
// map: AsyncHost/<>c::<MultiLineLambdaAsync>b__5_0(System.Int32) -> AsyncHost.MultiLineLambdaAsync/lambda@269:25
// map: AsyncHost/<>c::<IteratorWithLambda>b__8_0(System.Int32) -> AsyncHost.IteratorWithLambda/lambda@296:36
// map: AsyncHost/<>c::<NestedLambdaAsync>b__9_0(System.Collections.Generic.IEnumerable`1<System.Int32>) -> AsyncHost.NestedLambdaAsync/lambda@303:24, AsyncHost.NestedLambdaAsync/lambda@303:24/lambda@303:39
// map: AsyncHost/<>c__DisplayClass2_0::<CapturingLambdaAsync>b__0(System.Int32) -> AsyncHost.CapturingLambdaAsync/lambda@251:25
// map: AsyncHost/<>c__DisplayClass6_0/<<AsyncLambdaInAsync>b__0>d::MoveNext() -> AsyncHost.AsyncLambdaInAsync/lambda@278:29
// map: AsyncHost/<AsyncLambdaInAsync>d__6::MoveNext() -> AsyncHost.AsyncLambdaInAsync@276
// map: AsyncHost/<CapturingLambdaAsync>d__2::MoveNext() -> AsyncHost.CapturingLambdaAsync@248
// map: AsyncHost/<IteratorWithLambda>d__8::MoveNext() -> AsyncHost.IteratorWithLambda@294
// map: AsyncHost/<LocalInAsync>d__7::MoveNext() -> AsyncHost.LocalInAsync@286
// map: AsyncHost/<MultiLineLambdaAsync>d__5::MoveNext() -> AsyncHost.MultiLineLambdaAsync@266
// map: AsyncHost/<NestedLambdaAsync>d__9::MoveNext() -> AsyncHost.NestedLambdaAsync@300
// map: AsyncHost/<StaticLambdaAsync>d__1::MoveNext() -> AsyncHost.StaticLambdaAsync@242
// map: AsyncHost/<ThisLambdaAsync>d__3::MoveNext() -> AsyncHost.ThisLambdaAsync@254
// map: AsyncHost/<TwoLambdasOneLineAsync>d__4::MoveNext() -> AsyncHost.TwoLambdasOneLineAsync@260
// map: AsyncHost::Run(System.Func`1<System.Threading.Tasks.Task`1<System.Int32>>) -> AsyncHost.Run@323
// map: AsyncHost/<>c::<QueryInAsync>b__10_0(System.Int32) -> AsyncHost.QueryInAsync@306
// map: AsyncHost/<>c::<QueryInAsync>b__10_1(System.Int32) -> AsyncHost.QueryInAsync@306
// map: AsyncHost/<QueryInAsync>d__10::MoveNext() -> AsyncHost.QueryInAsync@306
// map: AsyncHost/<>c__DisplayClass11_0/<<AsyncLambdaArgumentAsync>b__0>d::MoveNext() -> AsyncHost.AsyncLambdaArgumentAsync/lambda@316:26
// map: AsyncHost/<AsyncLambdaArgumentAsync>d__11::MoveNext() -> AsyncHost.AsyncLambdaArgumentAsync@314
//
// Expected NO DATA: coverlet records a line once per file, so the units that share a line with the one
// it kept reach no method: the initialiser `= seed` beside get_Seed, set_Shared beside get_Shared and
// the other positional accessors beside get_A (a collector fact the gate must not read as "untested").
// nodata: MappingBase..ctor init Seed@24
// nodata: Mapping.set_Shared@45
// nodata: MappingRecord.get_B@221
// nodata: MappingRecord.set_A@221
// nodata: MappingRecord.set_B@221
