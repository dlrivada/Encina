```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error         | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|--------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |            NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       8.716 μs |      1.458 μs |     0.0799 μs | 0.000 |    0.00 |    1 | 0.5341 |    8.9 KB |        0.82 |
| EncinaRefitCall_Batch10     |      31.394 μs |     14.670 μs |     0.8041 μs | 0.001 |    0.00 |    2 | 1.0986 |  18.63 KB |        1.73 |
| DirectRefitCall_Baseline    |  34,374.311 μs | 39,604.873 μs | 2,170.8767 μs | 1.000 |    0.00 |    3 |      - |  10.79 KB |        1.00 |
| DirectRefitCall_Batch10     |  55,394.145 μs | 95,277.615 μs | 5,222.4876 μs | 1.616 |    0.16 |    4 |      - |  95.62 KB |        8.86 |
| DirectRefitCall_Sequential5 | 215,193.997 μs | 48,332.091 μs | 2,649.2450 μs | 6.276 |    0.34 |    5 |      - |  63.42 KB |        5.88 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
