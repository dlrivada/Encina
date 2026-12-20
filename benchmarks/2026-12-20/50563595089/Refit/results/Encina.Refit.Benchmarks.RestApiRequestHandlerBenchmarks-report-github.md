```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.61 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                      | Mean          | Error         | StdDev         | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|--------------:|---------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |            NA |             NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      5.995 μs |     0.0506 μs |      0.0692 μs | 0.000 |    0.00 |    1 | 0.5417 |    8.9 KB |        0.96 |
| EncinaRefitCall_Batch10     |     21.923 μs |     0.1389 μs |      0.2080 μs | 0.002 |    0.00 |    2 | 1.1292 |  18.62 KB |        2.02 |
| DirectRefitCall_Baseline    | 12,700.561 μs |   637.0467 μs |    933.7749 μs | 1.000 |    0.00 |    3 |      - |   9.24 KB |        1.00 |
| DirectRefitCall_Batch10     | 16,903.539 μs | 1,577.9040 μs |  2,212.0013 μs | 1.338 |    0.20 |    4 |      - |  95.34 KB |       10.32 |
| DirectRefitCall_Sequential5 | 71,297.616 μs | 6,712.8995 μs | 10,047.5528 μs | 5.642 |    0.88 |    5 |      - |  45.99 KB |        4.98 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
