```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error           | StdDev         | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|----------------:|---------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |              NA |             NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      8.677 μs |       0.4774 μs |      0.0262 μs | 0.000 |    0.00 |    1 | 0.5341 |    8.9 KB |        0.91 |
| EncinaRefitCall_Batch10     |     29.276 μs |       2.9425 μs |      0.1613 μs | 0.001 |    0.00 |    2 | 1.1292 |  18.63 KB |        1.90 |
| DirectRefitCall_Baseline    | 19,718.593 μs |   3,105.0893 μs |    170.2004 μs | 1.000 |    0.00 |    3 |      - |   9.81 KB |        1.00 |
| DirectRefitCall_Batch10     | 58,599.371 μs | 337,012.8729 μs | 18,472.8128 μs | 2.972 |    0.81 |    4 |      - |  95.77 KB |        9.76 |
| DirectRefitCall_Sequential5 | 97,477.125 μs |  57,760.6339 μs |  3,166.0553 μs | 4.944 |    0.14 |    5 |      - |  46.19 KB |        4.71 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
