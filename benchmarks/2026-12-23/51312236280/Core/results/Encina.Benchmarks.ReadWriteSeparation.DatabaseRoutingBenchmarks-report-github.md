```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.78 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,323.3 ns | 68,050.5 ns | 3,730.08 ns | 2,514.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   150.3 ns |    310.9 ns |    17.04 ns |   141.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 3,939.3 ns | 63,688.7 ns | 3,490.99 ns | 2,153.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   154.0 ns |    701.1 ns |    38.43 ns |   171.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   186.7 ns |    278.7 ns |    15.28 ns |   190.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   173.7 ns |    288.7 ns |    15.82 ns |   170.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   183.7 ns |    382.8 ns |    20.98 ns |   191.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 5,058.0 ns | 98,557.9 ns | 5,402.29 ns | 2,234.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 3,808.7 ns | 59,852.7 ns | 3,280.73 ns | 2,223.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 3,609.0 ns | 71,018.1 ns | 3,892.74 ns | 1,442.0 ns |      96 B |
