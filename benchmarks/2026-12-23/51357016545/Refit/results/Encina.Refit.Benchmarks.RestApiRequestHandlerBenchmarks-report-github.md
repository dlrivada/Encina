```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      8.543 μs |      0.4478 μs |     0.0245 μs | 0.001 |    0.00 |    1 | 0.5341 |    8.9 KB |        0.96 |
| EncinaRefitCall_Batch10     |     29.694 μs |      0.2463 μs |     0.0135 μs | 0.002 |    0.00 |    2 | 1.1292 |  18.63 KB |        2.02 |
| DirectRefitCall_Baseline    | 15,794.983 μs | 11,403.4429 μs |   625.0612 μs | 1.000 |    0.00 |    3 |      - |   9.25 KB |        1.00 |
| DirectRefitCall_Batch10     | 35,406.656 μs | 20,698.5085 μs | 1,134.5551 μs | 2.244 |    0.10 |    4 |      - |   95.9 KB |       10.37 |
| DirectRefitCall_Sequential5 | 84,490.498 μs | 97,436.9659 μs | 5,340.8489 μs | 5.355 |    0.34 |    5 |      - |  46.16 KB |        4.99 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
