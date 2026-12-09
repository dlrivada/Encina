```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.73 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean           | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |---------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |             NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |       5.955 μs |      0.8946 μs |     0.0490 μs | 0.000 |    0.00 |    1 | 0.5417 |    8.9 KB |        0.67 |
| EncinaRefitCall_Batch10     |      22.653 μs |      3.8579 μs |     0.2115 μs | 0.001 |    0.00 |    2 | 1.1292 |  18.62 KB |        1.41 |
| DirectRefitCall_Baseline    |  40,211.745 μs | 10,088.9158 μs |   553.0075 μs | 1.000 |    0.00 |    3 |      - |  13.25 KB |        1.00 |
| DirectRefitCall_Batch10     |  94,938.813 μs | 77,661.7706 μs | 4,256.9037 μs | 2.361 |    0.10 |    4 |      - |  95.67 KB |        7.22 |
| DirectRefitCall_Sequential5 | 209,583.931 μs | 61,241.2737 μs | 3,356.8409 μs | 5.213 |    0.10 |    5 |      - |  46.81 KB |        3.53 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
