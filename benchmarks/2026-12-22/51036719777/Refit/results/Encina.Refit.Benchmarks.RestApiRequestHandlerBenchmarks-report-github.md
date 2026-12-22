```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.73GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.25 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error         | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|--------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |            NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      5.264 μs |      1.817 μs |     0.0996 μs | 0.000 |    0.00 |    1 | 0.5417 |    8.9 KB |        0.96 |
| EncinaRefitCall_Batch10     |     18.771 μs |      3.396 μs |     0.1861 μs | 0.001 |    0.00 |    2 | 1.1292 |  18.62 KB |        2.01 |
| DirectRefitCall_Baseline    | 17,708.131 μs | 14,295.598 μs |   783.5899 μs | 1.000 |    0.00 |    3 |      - |   9.25 KB |        1.00 |
| DirectRefitCall_Batch10     | 24,244.795 μs | 54,915.656 μs | 3,010.1124 μs | 1.371 |    0.16 |    4 |      - |  95.33 KB |       10.30 |
| DirectRefitCall_Sequential5 | 90,211.402 μs | 48,640.172 μs | 2,666.1320 μs | 5.101 |    0.24 |    5 |      - |  46.16 KB |        4.99 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
