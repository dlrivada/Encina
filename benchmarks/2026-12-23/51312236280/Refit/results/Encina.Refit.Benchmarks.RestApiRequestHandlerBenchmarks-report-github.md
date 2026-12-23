```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error           | StdDev         | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|----------------:|---------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |              NA |             NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       8.354 μs |       0.9664 μs |      0.0530 μs | 0.000 |    0.00 |    1 | 0.5341 |    8.9 KB |        0.96 |
| EncinaRefitCall_Batch10     |      29.231 μs |       2.4049 μs |      0.1318 μs | 0.001 |    0.00 |    2 | 1.0986 |  18.63 KB |        2.01 |
| DirectRefitCall_Baseline    |  23,713.403 μs |   1,174.5969 μs |     64.3836 μs | 1.000 |    0.00 |    3 |      - |   9.25 KB |        1.00 |
| DirectRefitCall_Batch10     |  29,895.963 μs |   5,744.0026 μs |    314.8482 μs | 1.261 |    0.01 |    4 |      - |  95.55 KB |       10.33 |
| DirectRefitCall_Sequential5 | 136,256.028 μs | 413,298.9860 μs | 22,654.3121 μs | 5.746 |    0.83 |    5 |      - |  58.94 KB |        6.37 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
