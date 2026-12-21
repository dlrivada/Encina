```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.09 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev      | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |          NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      6.530 μs |      0.2172 μs |   0.0119 μs | 0.000 |    0.00 |    1 | 0.1068 |    8.9 KB |        0.96 |
| EncinaRefitCall_Batch10     |     28.100 μs |      0.9661 μs |   0.0530 μs | 0.002 |    0.00 |    2 | 0.2136 |  18.63 KB |        2.02 |
| DirectRefitCall_Baseline    | 15,896.524 μs |  5,757.8442 μs | 315.6069 μs | 1.000 |    0.00 |    3 |      - |   9.24 KB |        1.00 |
| DirectRefitCall_Batch10     | 23,509.578 μs | 17,370.0614 μs | 952.1117 μs | 1.479 |    0.06 |    4 |      - |  95.24 KB |       10.31 |
| DirectRefitCall_Sequential5 | 99,492.576 μs |  6,781.1600 μs | 371.6983 μs | 6.260 |    0.11 |    5 |      - |  46.31 KB |        5.01 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
