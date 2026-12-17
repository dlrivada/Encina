```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      7.909 μs |      0.5598 μs |     0.0307 μs | 0.001 |    0.00 |    1 | 0.5341 |    8.9 KB |        0.89 |
| EncinaRefitCall_Batch10     |     30.433 μs |     22.1766 μs |     1.2156 μs | 0.002 |    0.00 |    2 | 1.1292 |  18.63 KB |        1.87 |
| DirectRefitCall_Baseline    | 12,870.525 μs | 14,494.5407 μs |   794.4947 μs | 1.000 |    0.00 |    3 |      - |   9.97 KB |        1.00 |
| DirectRefitCall_Batch10     | 16,656.429 μs | 24,647.6317 μs | 1,351.0199 μs | 1.297 |    0.11 |    4 |      - |  95.23 KB |        9.55 |
| DirectRefitCall_Sequential5 | 67,936.643 μs | 32,962.9443 μs | 1,806.8102 μs | 5.291 |    0.30 |    5 |      - |  46.02 KB |        4.61 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
