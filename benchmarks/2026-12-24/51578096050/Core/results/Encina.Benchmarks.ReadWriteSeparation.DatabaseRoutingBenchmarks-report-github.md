```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.75 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,266.3 ns | 65,779.8 ns | 3,605.61 ns | 2,614.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   136.7 ns |    690.7 ns |    37.86 ns |   120.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,856.0 ns | 67,420.8 ns | 3,695.56 ns | 1,813.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   146.7 ns |    737.3 ns |    40.41 ns |   170.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   200.3 ns |  1,750.9 ns |    95.97 ns |   150.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   154.0 ns |    521.5 ns |    28.58 ns |   170.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   163.7 ns |    596.9 ns |    32.72 ns |   150.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 3,795.3 ns | 63,659.1 ns | 3,489.37 ns | 2,073.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 3,725.7 ns | 59,874.3 ns | 3,281.91 ns | 2,214.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 3,462.0 ns | 64,210.7 ns | 3,519.61 ns | 1,833.0 ns |      96 B |
