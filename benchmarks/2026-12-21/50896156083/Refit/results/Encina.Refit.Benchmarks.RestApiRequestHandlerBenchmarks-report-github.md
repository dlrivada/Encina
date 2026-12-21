```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error           | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|----------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |              NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       6.115 μs |       0.4922 μs |     0.0270 μs | 0.000 |    0.00 |    1 | 0.5417 |    8.9 KB |        0.91 |
| EncinaRefitCall_Batch10     |      21.764 μs |       4.7911 μs |     0.2626 μs | 0.001 |    0.00 |    2 | 1.1292 |  18.62 KB |        1.91 |
| DirectRefitCall_Baseline    |  21,830.668 μs |  24,189.2057 μs | 1,325.8920 μs | 1.000 |    0.00 |    3 |      - |   9.75 KB |        1.00 |
| DirectRefitCall_Batch10     |  35,206.096 μs | 143,287.0704 μs | 7,854.0479 μs | 1.617 |    0.32 |    4 |      - |  96.09 KB |        9.86 |
| DirectRefitCall_Sequential5 | 100,633.250 μs |  83,655.2812 μs | 4,585.4283 μs | 4.621 |    0.30 |    5 |      - |  48.87 KB |        5.01 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
