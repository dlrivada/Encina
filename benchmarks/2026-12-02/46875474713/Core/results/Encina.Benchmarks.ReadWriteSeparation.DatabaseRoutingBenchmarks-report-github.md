```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean        | Error        | StdDev       | Median     | Allocated |
|--------------------------------------- |------------:|-------------:|-------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    |  7,923.3 ns | 103,449.1 ns |  5,670.39 ns | 4,894.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |    280.0 ns |   2,295.4 ns |    125.82 ns |   259.0 ns |         - |
| DatabaseRoutingScope.ForRead()         |  5,545.3 ns |  95,937.4 ns |  5,258.65 ns | 3,280.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |    364.0 ns |   3,156.2 ns |    173.00 ns |   364.0 ns |         - |
| &#39;Read HasIntent&#39;                       |    306.0 ns |   1,397.5 ns |     76.60 ns |   288.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |    252.0 ns |   1,945.9 ns |    106.66 ns |   220.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |    270.0 ns |   1,393.3 ns |     76.37 ns |   239.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        | 10,289.3 ns | 245,159.8 ns | 13,438.04 ns | 3,134.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   |  5,087.7 ns |  88,599.0 ns |  4,856.41 ns | 2,821.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         |  4,337.0 ns |  85,675.3 ns |  4,696.15 ns | 1,990.0 ns |      96 B |
