```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean        | Error        | StdDev      | Median      | Allocated |
|--------------------------------------- |------------:|-------------:|------------:|------------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 3,161.67 ns | 56,000.90 ns | 3,069.60 ns | 1,573.00 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |    93.33 ns |  1,114.71 ns |    61.10 ns |    80.00 ns |         - |
| DatabaseRoutingScope.ForRead()         | 2,600.67 ns | 50,624.28 ns | 2,774.89 ns | 1,282.00 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   173.67 ns |    697.17 ns |    38.21 ns |   190.00 ns |         - |
| &#39;Read HasIntent&#39;                       |   106.67 ns |  1,037.38 ns |    56.86 ns |    90.00 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   150.33 ns |  1,267.95 ns |    69.50 ns |   150.00 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   150.33 ns |  1,430.75 ns |    78.42 ns |   190.00 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 2,824.33 ns | 52,009.83 ns | 2,850.83 ns | 1,683.00 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 2,787.67 ns | 58,337.55 ns | 3,197.68 ns | 1,182.00 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 2,647.33 ns | 61,295.00 ns | 3,359.79 ns |   911.00 ns |      96 B |
