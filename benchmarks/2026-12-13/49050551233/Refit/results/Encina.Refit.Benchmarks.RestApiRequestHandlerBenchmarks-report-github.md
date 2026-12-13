```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.72 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                      | Mean          | Error       | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |          NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      6.112 μs |   0.0501 μs |     0.0734 μs | 0.001 |    0.00 |    1 | 0.5417 |    8.9 KB |        0.94 |
| EncinaRefitCall_Batch10     |     21.727 μs |   0.1951 μs |     0.2860 μs | 0.002 |    0.00 |    2 | 1.1292 |  18.62 KB |        1.97 |
| DirectRefitCall_Baseline    | 12,110.280 μs | 300.3371 μs |   430.7345 μs | 1.000 |    0.00 |    3 |      - |   9.45 KB |        1.00 |
| DirectRefitCall_Batch10     | 14,854.369 μs | 995.2847 μs | 1,489.6954 μs | 1.228 |    0.13 |    4 |      - |  95.16 KB |       10.07 |
| DirectRefitCall_Sequential5 | 60,454.785 μs | 915.4765 μs | 1,222.1349 μs | 4.998 |    0.20 |    5 |      - |  45.98 KB |        4.87 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
