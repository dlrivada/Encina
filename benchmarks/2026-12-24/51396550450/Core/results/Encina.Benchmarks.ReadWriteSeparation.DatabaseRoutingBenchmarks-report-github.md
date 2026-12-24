```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.74 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean       | Error       | StdDev      | Median     | Allocated |
|--------------------------------------- |-----------:|------------:|------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 4,496.7 ns | 73,617.7 ns | 4,035.23 ns | 2,664.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |   133.3 ns |    759.5 ns |    41.63 ns |   120.0 ns |         - |
| DatabaseRoutingScope.ForRead()         | 5,205.0 ns | 72,999.5 ns | 4,001.35 ns | 2,945.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |   170.0 ns |    364.9 ns |    20.00 ns |   170.0 ns |         - |
| &#39;Read HasIntent&#39;                       |   147.0 ns |    567.3 ns |    31.10 ns |   140.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |   186.7 ns |    459.1 ns |    25.17 ns |   190.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |   143.7 ns |    458.0 ns |    25.11 ns |   141.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 4,046.3 ns | 62,690.3 ns | 3,436.26 ns | 2,644.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   | 4,213.0 ns | 68,562.0 ns | 3,758.12 ns | 2,634.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         | 3,531.7 ns | 72,423.9 ns | 3,969.80 ns | 1,552.0 ns |      96 B |
