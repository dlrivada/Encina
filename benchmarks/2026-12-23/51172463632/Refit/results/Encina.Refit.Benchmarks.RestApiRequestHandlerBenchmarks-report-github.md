```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      6.146 μs |      2.9246 μs |     0.1603 μs | 0.000 |    0.00 |    1 | 0.5417 |    8.9 KB |        0.96 |
| EncinaRefitCall_Batch10     |     21.836 μs |      0.3598 μs |     0.0197 μs | 0.001 |    0.00 |    2 | 1.1292 |  18.62 KB |        2.01 |
| DirectRefitCall_Baseline    | 18,806.926 μs | 16,690.6110 μs |   914.8687 μs | 1.000 |    0.00 |    3 |      - |   9.27 KB |        1.00 |
| DirectRefitCall_Batch10     | 26,797.672 μs | 62,838.0459 μs | 3,444.3653 μs | 1.427 |    0.17 |    4 |      - |  95.72 KB |       10.32 |
| DirectRefitCall_Sequential5 | 84,754.928 μs | 23,878.5836 μs | 1,308.8657 μs | 4.514 |    0.20 |    5 |      - |  46.57 KB |        5.02 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
