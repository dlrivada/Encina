```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.63 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       7.877 μs |      0.7277 μs |     0.0399 μs | 0.000 |    0.00 |    1 | 0.5341 |    8.9 KB |        0.96 |
| EncinaRefitCall_Batch10     |      28.382 μs |      5.7532 μs |     0.3154 μs | 0.001 |    0.00 |    2 | 1.1292 |  18.62 KB |        2.02 |
| DirectRefitCall_Baseline    |  31,599.415 μs | 17,609.2359 μs |   965.2216 μs | 1.000 |    0.00 |    3 |      - |   9.24 KB |        1.00 |
| DirectRefitCall_Batch10     |  40,044.332 μs | 28,720.6671 μs | 1,574.2767 μs | 1.268 |    0.05 |    4 |      - |   95.5 KB |       10.34 |
| DirectRefitCall_Sequential5 | 164,511.979 μs | 39,583.1140 μs | 2,169.6841 μs | 5.209 |    0.15 |    5 |      - |  54.92 KB |        5.95 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
