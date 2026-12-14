```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.7 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       5.782 μs |      0.4522 μs |     0.0248 μs | 0.000 |    0.00 |    1 | 0.5417 |    8.9 KB |        0.96 |
| EncinaRefitCall_Batch10     |      22.127 μs |      6.5191 μs |     0.3573 μs | 0.001 |    0.00 |    2 | 1.1292 |  18.62 KB |        2.01 |
| DirectRefitCall_Baseline    |  23,314.172 μs |  4,067.8821 μs |   222.9743 μs | 1.000 |    0.00 |    3 |      - |   9.25 KB |        1.00 |
| DirectRefitCall_Sequential5 | 127,637.908 μs | 43,358.6167 μs | 2,376.6321 μs | 5.475 |    0.10 |    4 |      - |   50.8 KB |        5.49 |
| DirectRefitCall_Batch10     | 131,855.200 μs | 24,154.7678 μs | 1,324.0043 μs | 5.656 |    0.07 |    4 |      - |  96.75 KB |       10.46 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
