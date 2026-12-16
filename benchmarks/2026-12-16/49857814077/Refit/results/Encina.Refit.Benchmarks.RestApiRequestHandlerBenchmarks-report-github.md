```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.94 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error           | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|----------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |              NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       5.490 μs |       0.2205 μs |     0.0121 μs | 0.000 |    0.00 |    1 | 0.1068 |    8.9 KB |        0.70 |
| EncinaRefitCall_Batch10     |      24.078 μs |       5.9666 μs |     0.3271 μs | 0.001 |    0.00 |    2 | 0.2136 |  18.64 KB |        1.47 |
| DirectRefitCall_Baseline    |  35,265.042 μs |   6,967.4210 μs |   381.9079 μs | 1.000 |    0.00 |    3 |      - |  12.69 KB |        1.00 |
| DirectRefitCall_Batch10     |  53,954.625 μs |  42,036.6552 μs | 2,304.1709 μs | 1.530 |    0.06 |    4 |      - |  95.92 KB |        7.56 |
| DirectRefitCall_Sequential5 | 267,778.242 μs | 164,642.9512 μs | 9,024.6358 μs | 7.594 |    0.23 |    5 |      - |   63.8 KB |        5.03 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
