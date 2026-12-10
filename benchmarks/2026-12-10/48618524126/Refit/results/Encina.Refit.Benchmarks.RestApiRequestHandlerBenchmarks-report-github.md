```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.77GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.75 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error           | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|----------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |              NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       8.448 μs |       1.5947 μs |     0.0874 μs | 0.000 |    0.00 |    1 | 0.5341 |    8.9 KB |        0.62 |
| EncinaRefitCall_Batch10     |      29.579 μs |       0.8805 μs |     0.0483 μs | 0.001 |    0.00 |    2 | 1.1292 |  18.63 KB |        1.29 |
| DirectRefitCall_Batch10     |  45,845.097 μs |  20,866.9847 μs | 1,143.7898 μs | 0.951 |    0.03 |    3 |      - |  95.81 KB |        6.63 |
| DirectRefitCall_Baseline    |  48,239.925 μs |  20,995.5419 μs | 1,150.8365 μs | 1.000 |    0.00 |    3 |      - |  14.46 KB |        1.00 |
| DirectRefitCall_Sequential5 | 232,354.895 μs | 127,678.2096 μs | 6,998.4735 μs | 4.818 |    0.16 |    4 |      - |   46.8 KB |        3.24 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
