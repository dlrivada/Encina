```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.77 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      7.667 μs |       1.113 μs |     0.0610 μs | 0.001 |    0.00 |    1 | 0.1068 |   8.83 KB |        0.97 |
| EncinaRefitCall_Batch10     |     19.087 μs |       6.048 μs |     0.3315 μs | 0.003 |    0.00 |    2 | 0.2136 |  18.42 KB |        2.03 |
| DirectRefitCall_Baseline    |  7,466.312 μs |   3,067.703 μs |   168.1512 μs | 1.000 |    0.00 |    3 |      - |   9.06 KB |        1.00 |
| DirectRefitCall_Batch10     | 13,369.911 μs |   8,695.984 μs |   476.6562 μs | 1.791 |    0.07 |    4 |      - |  92.81 KB |       10.24 |
| DirectRefitCall_Sequential5 | 47,035.275 μs | 123,050.879 μs | 6,744.8339 μs | 6.302 |    0.79 |    5 |      - |  45.88 KB |        5.06 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
