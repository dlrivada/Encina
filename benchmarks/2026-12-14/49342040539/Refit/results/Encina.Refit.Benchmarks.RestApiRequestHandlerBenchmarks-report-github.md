```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      5.735 μs |      0.4586 μs |     0.0251 μs | 0.000 |    0.00 |    1 | 0.5417 |    8.9 KB |        0.97 |
| EncinaRefitCall_Batch10     |     22.248 μs |      1.5378 μs |     0.0843 μs | 0.001 |    0.00 |    2 | 1.1292 |  18.62 KB |        2.02 |
| DirectRefitCall_Baseline    | 14,843.298 μs |  7,346.3692 μs |   402.6793 μs | 1.000 |    0.00 |    3 |      - |    9.2 KB |        1.00 |
| DirectRefitCall_Batch10     | 17,793.518 μs |  4,132.8134 μs |   226.5334 μs | 1.199 |    0.03 |    4 |      - |  95.43 KB |       10.38 |
| DirectRefitCall_Sequential5 | 72,596.085 μs | 83,437.9199 μs | 4,573.5140 μs | 4.893 |    0.29 |    5 |      - |  54.05 KB |        5.88 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
