```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.98 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      4.142 μs |      0.6675 μs |     0.0366 μs | 0.000 |    0.00 |    1 | 0.5341 |   8.78 KB |        0.96 |
| EncinaRefitCall_Batch10     |     15.626 μs |      1.1899 μs |     0.0652 μs | 0.001 |    0.00 |    2 | 1.0986 |  18.39 KB |        2.00 |
| DirectRefitCall_Baseline    | 13,545.505 μs |  4,172.8783 μs |   228.7295 μs | 1.000 |    0.00 |    3 |      - |   9.19 KB |        1.00 |
| DirectRefitCall_Batch10     | 19,129.595 μs | 15,759.0402 μs |   863.8062 μs | 1.413 |    0.06 |    4 |      - |  95.46 KB |       10.38 |
| DirectRefitCall_Sequential5 | 70,878.212 μs | 34,815.6393 μs | 1,908.3627 μs | 5.234 |    0.14 |    5 |      - |  46.12 KB |        5.02 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
