```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.77 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      4.833 μs |      0.5279 μs |     0.0289 μs | 0.000 |    0.00 |    1 | 0.1068 |   8.78 KB |        0.88 |
| EncinaRefitCall_Batch10     |     15.509 μs |      0.7435 μs |     0.0408 μs | 0.001 |    0.00 |    2 | 0.2136 |  18.41 KB |        1.85 |
| DirectRefitCall_Baseline    | 12,480.397 μs |  7,543.1529 μs |   413.4657 μs | 1.000 |    0.00 |    3 |      - |   9.97 KB |        1.00 |
| DirectRefitCall_Batch10     | 16,258.353 μs |  8,986.3193 μs |   492.5705 μs | 1.304 |    0.05 |    4 |      - |  95.24 KB |        9.55 |
| DirectRefitCall_Sequential5 | 70,177.079 μs | 38,230.8236 μs | 2,095.5605 μs | 5.627 |    0.22 |    5 |      - |  46.05 KB |        4.62 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
