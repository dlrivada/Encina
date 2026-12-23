```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.05GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      6.599 μs |      0.4743 μs |     0.0260 μs | 0.000 |    0.00 |    1 | 0.1068 |    8.9 KB |        0.97 |
| EncinaRefitCall_Batch10     |     28.479 μs |      2.7445 μs |     0.1504 μs | 0.002 |    0.00 |    2 | 0.2136 |  18.63 KB |        2.03 |
| DirectRefitCall_Baseline    | 14,400.805 μs | 10,944.8775 μs |   599.9257 μs | 1.000 |    0.00 |    3 |      - |   9.19 KB |        1.00 |
| DirectRefitCall_Batch10     | 17,847.037 μs | 10,376.5505 μs |   568.7738 μs | 1.241 |    0.06 |    4 |      - |   95.3 KB |       10.37 |
| DirectRefitCall_Sequential5 | 62,159.899 μs | 35,286.0897 μs | 1,934.1497 μs | 4.321 |    0.19 |    5 |      - |  46.18 KB |        5.02 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
