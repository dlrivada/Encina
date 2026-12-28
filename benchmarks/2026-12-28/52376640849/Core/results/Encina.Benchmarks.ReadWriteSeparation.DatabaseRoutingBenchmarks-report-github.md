```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.37 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,450.0 ns | 63,325.3 ns | 3,471.07 ns | 2,754.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   176.7 ns |    557.4 ns |    30.55 ns |   170.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,149.3 ns | 67,378.4 ns | 3,693.24 ns | 2,484.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   160.7 ns |    650.2 ns |    35.64 ns |   171.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   203.3 ns |    278.7 ns |    15.28 ns |   200.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   307.3 ns |    848.0 ns |    46.48 ns |   281.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   197.3 ns |    270.8 ns |    14.84 ns |   201.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 3,995.7 ns | 65,277.2 ns | 3,578.07 ns | 2,113.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,052.7 ns | 66,795.4 ns | 3,661.28 ns | 2,173.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 3,695.3 ns | 64,981.5 ns | 3,561.86 ns | 1,973.0 ns |      96 B |
