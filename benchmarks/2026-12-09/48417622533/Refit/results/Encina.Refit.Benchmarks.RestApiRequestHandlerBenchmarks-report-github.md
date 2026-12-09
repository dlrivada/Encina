```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      5.153 μs |      0.1273 μs |     0.0070 μs | 0.000 |    0.00 |    1 | 0.1068 |    8.9 KB |        0.97 |
| EncinaRefitCall_Batch10     |     15.772 μs |      1.6946 μs |     0.0929 μs | 0.001 |    0.00 |    2 | 0.2136 |  18.64 KB |        2.02 |
| DirectRefitCall_Baseline    | 14,971.117 μs | 40,374.2955 μs | 2,213.0514 μs | 1.000 |    0.00 |    3 |      - |   9.21 KB |        1.00 |
| DirectRefitCall_Batch10     | 18,320.622 μs | 44,859.8539 μs | 2,458.9200 μs | 1.241 |    0.21 |    4 |      - |  95.29 KB |       10.34 |
| DirectRefitCall_Sequential5 | 71,811.728 μs |  9,329.4764 μs |   511.3801 μs | 4.863 |    0.59 |    5 |      - |  48.29 KB |        5.24 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
