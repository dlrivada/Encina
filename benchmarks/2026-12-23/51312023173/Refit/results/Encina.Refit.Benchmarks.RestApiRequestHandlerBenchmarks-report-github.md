```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error         | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|--------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |            NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      6.238 μs |      1.185 μs |     0.0650 μs | 0.001 |    0.00 |    1 | 0.1068 |    8.9 KB |        0.97 |
| EncinaRefitCall_Batch10     |     27.617 μs |      8.260 μs |     0.4527 μs | 0.003 |    0.00 |    2 | 0.2136 |  18.62 KB |        2.03 |
| DirectRefitCall_Baseline    |  8,872.186 μs |  2,890.349 μs |   158.4298 μs | 1.000 |    0.00 |    3 |      - |   9.19 KB |        1.00 |
| DirectRefitCall_Batch10     | 23,987.184 μs |  7,589.290 μs |   415.9946 μs | 2.704 |    0.06 |    4 |      - |  95.28 KB |       10.36 |
| DirectRefitCall_Sequential5 | 45,507.991 μs | 75,523.323 μs | 4,139.6882 μs | 5.130 |    0.41 |    5 |      - |  45.87 KB |        4.99 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
