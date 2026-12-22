```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,516.3 ns | 63,802.1 ns | 3,497.21 ns | 2,623.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   183.7 ns |    100.5 ns |     5.51 ns |   181.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 4,105.7 ns | 67,300.4 ns | 3,688.96 ns | 2,123.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   156.7 ns |    379.8 ns |    20.82 ns |   150.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   173.7 ns |    431.9 ns |    23.67 ns |   160.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   160.0 ns |    364.9 ns |    20.00 ns |   160.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   253.7 ns |  3,280.8 ns |   179.83 ns |   160.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,065.7 ns | 59,589.2 ns | 3,266.28 ns | 2,643.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,102.7 ns | 64,193.9 ns | 3,518.68 ns | 2,223.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 3,585.0 ns | 60,976.6 ns | 3,342.33 ns | 2,183.0 ns |      96 B |
