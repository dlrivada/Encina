```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.92GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.72 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean       | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |-----------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| DirectRefitCall_Baseline    |   6.814 μs |  2.385 μs | 0.1307 μs |  1.00 |    0.00 |    1 | 0.0458 |   4.16 KB |        1.00 |
| EncinaRefitCall             |  11.527 μs |  1.333 μs | 0.0731 μs |  1.69 |    0.03 |    2 | 0.0763 |   6.78 KB |        1.63 |
| DirectRefitCall_Sequential5 |  34.521 μs |  3.333 μs | 0.1827 μs |  5.07 |    0.09 |    3 | 0.2441 |  20.71 KB |        4.97 |
| EncinaRefitCall_Sequential5 |  58.185 μs |  5.497 μs | 0.3013 μs |  8.54 |    0.15 |    4 | 0.3662 |   33.8 KB |        8.12 |
| DirectRefitCall_Batch10     |  70.022 μs |  2.848 μs | 0.1561 μs | 10.28 |    0.17 |    5 | 0.4883 |  41.73 KB |       10.02 |
| EncinaRefitCall_Batch10     | 152.350 μs | 37.812 μs | 2.0726 μs | 22.36 |    0.45 |    6 | 0.7324 |  68.75 KB |       16.51 |
