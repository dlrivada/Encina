```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 0.80GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.96 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev       | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|-------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |           NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      10.44 μs |       3.207 μs |     0.176 μs | 0.001 |    0.00 |    1 | 0.3510 |   8.83 KB |        0.83 |
| EncinaRefitCall_Batch10     |      42.87 μs |       4.677 μs |     0.256 μs | 0.002 |    0.00 |    2 | 0.7324 |  18.42 KB |        1.73 |
| DirectRefitCall_Baseline    |  20,601.62 μs |  48,612.116 μs | 2,664.594 μs | 1.000 |    0.00 |    3 |      - |  10.67 KB |        1.00 |
| DirectRefitCall_Batch10     |  27,924.67 μs |  65,970.066 μs | 3,616.042 μs | 1.370 |    0.21 |    4 |      - |  94.53 KB |        8.86 |
| DirectRefitCall_Sequential5 | 102,242.95 μs | 136,285.918 μs | 7,470.291 μs | 5.017 |    0.63 |    5 |      - |  53.85 KB |        5.05 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
