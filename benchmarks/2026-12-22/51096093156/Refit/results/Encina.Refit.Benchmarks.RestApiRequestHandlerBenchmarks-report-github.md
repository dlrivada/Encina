```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.07 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       6.407 μs |      0.2091 μs |     0.0115 μs | 0.000 |    0.00 |    1 | 0.1068 |    8.9 KB |        0.82 |
| EncinaRefitCall_Batch10     |      27.441 μs |      3.1629 μs |     0.1734 μs | 0.001 |    0.00 |    2 | 0.2136 |  18.63 KB |        1.71 |
| DirectRefitCall_Baseline    |  42,572.615 μs | 37,415.7243 μs | 2,050.8821 μs | 1.000 |    0.00 |    3 |      - |  10.88 KB |        1.00 |
| DirectRefitCall_Batch10     |  49,033.958 μs |  5,462.1862 μs |   299.4009 μs | 1.154 |    0.05 |    3 |      - |  95.99 KB |        8.82 |
| DirectRefitCall_Sequential5 | 138,697.645 μs | 20,244.6787 μs | 1,109.6792 μs | 3.263 |    0.14 |    4 |      - |  59.52 KB |        5.47 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
