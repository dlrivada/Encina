```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       5.704 μs |      0.4914 μs |     0.0269 μs | 0.000 |    0.00 |    1 | 0.5417 |    8.9 KB |        0.94 |
| EncinaRefitCall_Batch10     |      21.738 μs |      1.6378 μs |     0.0898 μs | 0.001 |    0.00 |    2 | 1.1292 |  18.62 KB |        1.96 |
| DirectRefitCall_Baseline    |  39,067.757 μs |  7,885.8826 μs |   432.2518 μs | 1.000 |    0.00 |    3 |      - |   9.48 KB |        1.00 |
| DirectRefitCall_Batch10     |  89,798.044 μs |  2,010.3124 μs |   110.1920 μs | 2.299 |    0.02 |    4 |      - |   96.2 KB |       10.15 |
| DirectRefitCall_Sequential5 | 216,155.460 μs | 71,382.4172 μs | 3,912.7112 μs | 5.533 |    0.10 |    5 |      - |  46.73 KB |        4.93 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
