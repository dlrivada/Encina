```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error          | StdDev         | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|---------------:|---------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |             NA |             NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       7.440 μs |       1.265 μs |      0.0693 μs | 0.000 |    0.00 |    1 | 0.5417 |    8.9 KB |        0.91 |
| EncinaRefitCall_Batch10     |      28.314 μs |       2.264 μs |      0.1241 μs | 0.002 |    0.00 |    2 | 1.1292 |  18.62 KB |        1.91 |
| DirectRefitCall_Baseline    |  18,449.312 μs |  12,770.742 μs |    700.0075 μs | 1.000 |    0.00 |    3 |      - |   9.75 KB |        1.00 |
| DirectRefitCall_Batch10     |  39,077.489 μs | 207,428.166 μs | 11,369.8378 μs | 2.120 |    0.54 |    4 |      - |  96.13 KB |        9.86 |
| DirectRefitCall_Sequential5 | 124,678.198 μs | 113,954.776 μs |  6,246.2458 μs | 6.764 |    0.37 |    5 |      - |  46.56 KB |        4.77 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
