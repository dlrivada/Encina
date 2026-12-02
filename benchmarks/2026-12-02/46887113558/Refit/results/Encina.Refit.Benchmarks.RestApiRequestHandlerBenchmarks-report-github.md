```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.92 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error           | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|----------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |              NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       6.281 μs |       0.9317 μs |     0.0511 μs | 0.000 |    0.00 |    1 | 0.5341 |   8.78 KB |        0.93 |
| EncinaRefitCall_Batch10     |      22.718 μs |       2.3066 μs |     0.1264 μs | 0.001 |    0.00 |    2 | 1.0986 |  18.38 KB |        1.95 |
| DirectRefitCall_Baseline    |  39,000.661 μs |   3,596.0896 μs |   197.1138 μs | 1.000 |    0.00 |    3 |      - |   9.41 KB |        1.00 |
| DirectRefitCall_Batch10     |  52,495.338 μs | 159,956.8190 μs | 8,767.7730 μs | 1.346 |    0.19 |    4 |      - |  95.89 KB |       10.19 |
| DirectRefitCall_Sequential5 | 121,935.845 μs |  25,745.4176 μs | 1,411.1932 μs | 3.127 |    0.03 |    5 |      - |  50.52 KB |        5.37 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
