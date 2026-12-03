```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.97GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.04 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      8.371 μs |      0.3698 μs |     0.0203 μs | 0.001 |    0.00 |    1 | 0.5341 |   8.78 KB |        0.93 |
| EncinaRefitCall_Batch10     |     29.375 μs |      6.2335 μs |     0.3417 μs | 0.004 |    0.00 |    2 | 1.0986 |  18.39 KB |        1.95 |
| DirectRefitCall_Baseline    |  7,572.006 μs |  4,735.4614 μs |   259.5666 μs | 1.000 |    0.00 |    3 |      - |   9.43 KB |        1.00 |
| DirectRefitCall_Batch10     | 14,892.025 μs | 27,800.3281 μs | 1,523.8298 μs | 1.968 |    0.18 |    4 |      - |  95.29 KB |       10.10 |
| DirectRefitCall_Sequential5 | 41,228.594 μs | 22,305.5839 μs | 1,222.6443 μs | 5.449 |    0.21 |    5 |      - |  47.19 KB |        5.00 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
