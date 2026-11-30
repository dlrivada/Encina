```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.2 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                 | Mean        | Error        | StdDev       | Median     | Allocated |
|--------------------------------------- |------------:|-------------:|-------------:|-----------:|----------:|
| &#39;Nested scopes (Read → ForceWrite)&#39;    | 12,611.0 ns | 260,073.5 ns | 14,255.51 ns | 5,192.0 ns |     840 B |
| &#39;Read CurrentIntent (AsyncLocal)&#39;      |    357.0 ns |   2,397.0 ns |    131.39 ns |   398.0 ns |         - |
| DatabaseRoutingScope.ForRead()         |  7,041.7 ns |  85,497.6 ns |  4,686.41 ns | 5,288.0 ns |     392 B |
| &#39;Read EffectiveIntent (null-coalesce)&#39; |    430.0 ns |     413.2 ns |     22.65 ns |   433.0 ns |         - |
| &#39;Read HasIntent&#39;                       |    454.3 ns |   4,680.2 ns |    256.54 ns |   402.0 ns |         - |
| &#39;Read IsReadIntent&#39;                    |    356.7 ns |     899.8 ns |     49.32 ns |   367.0 ns |         - |
| &#39;Read IsWriteIntent&#39;                   |    257.3 ns |   2,198.5 ns |    120.51 ns |   259.0 ns |         - |
| DatabaseRoutingScope.ForWrite()        |  6,036.3 ns |  80,606.9 ns |  4,418.34 ns | 4,059.0 ns |     392 B |
| DatabaseRoutingScope.ForForceWrite()   |  6,037.0 ns | 105,052.8 ns |  5,758.30 ns | 3,108.0 ns |     392 B |
| DatabaseRoutingContext.Clear()         |  5,879.7 ns |  85,729.8 ns |  4,699.14 ns | 4,031.0 ns |      96 B |
