```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.94 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error           | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|----------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |              NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       5.803 μs |       0.9588 μs |     0.0526 μs | 0.000 |    0.00 |    1 | 0.5341 |   8.78 KB |        0.82 |
| EncinaRefitCall_Batch10     |      21.970 μs |       3.2073 μs |     0.1758 μs | 0.001 |    0.00 |    2 | 1.0986 |  18.39 KB |        1.73 |
| DirectRefitCall_Baseline    |  39,673.394 μs |  16,125.4639 μs |   883.8911 μs | 1.000 |    0.00 |    3 |      - |  10.66 KB |        1.00 |
| DirectRefitCall_Batch10     | 142,307.000 μs | 150,126.2776 μs | 8,228.9279 μs | 3.588 |    0.19 |    4 |      - |  96.35 KB |        9.04 |
| DirectRefitCall_Sequential5 | 208,179.187 μs |  94,049.2614 μs | 5,155.1574 μs | 5.249 |    0.15 |    5 |      - |  46.83 KB |        4.40 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
