```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 3,552.0 ns | 54,739.0 ns | 3,000.43 ns | 1,993.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   330.7 ns |  4,612.8 ns |   252.84 ns |   291.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,197.7 ns | 62,237.7 ns | 3,411.46 ns | 1,552.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   156.7 ns |  1,827.4 ns |   100.17 ns |   150.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   170.0 ns |  1,424.9 ns |    78.10 ns |   130.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   150.3 ns |  1,750.9 ns |    95.97 ns |   100.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   130.3 ns |  1,861.4 ns |   102.03 ns |   110.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 2,970.7 ns | 57,128.5 ns | 3,131.41 ns | 1,562.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 2,941.0 ns | 58,037.8 ns | 3,181.25 ns | 1,262.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 3,762.7 ns | 98,841.9 ns | 5,417.86 ns |   822.0 ns |      96 B |
