```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.85GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.05 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 5,912.0 ns | 81,036.5 ns | 4,441.89 ns | 3,695.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   233.7 ns |    582.8 ns |    31.94 ns |   221.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,837.0 ns | 75,391.7 ns | 4,132.47 ns | 2,884.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   206.7 ns |    278.7 ns |    15.28 ns |   210.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   234.0 ns |  1,424.5 ns |    78.08 ns |   211.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   237.0 ns |    567.3 ns |    31.10 ns |   230.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   260.7 ns |    844.0 ns |    46.26 ns |   251.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 5,087.7 ns | 78,623.3 ns | 4,309.61 ns | 2,985.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 5,110.7 ns | 81,406.2 ns | 4,462.15 ns | 3,014.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 4,373.3 ns | 76,375.4 ns | 4,186.39 ns | 2,464.0 ns |      96 B |
