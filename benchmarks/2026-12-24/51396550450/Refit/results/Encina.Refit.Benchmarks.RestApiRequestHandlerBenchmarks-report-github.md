```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      8.512 μs |      0.6372 μs |     0.0349 μs | 0.001 |    0.00 |    1 | 0.5341 |    8.9 KB |        0.94 |
| EncinaRefitCall_Batch10     |     29.136 μs |      3.4422 μs |     0.1887 μs | 0.003 |    0.00 |    2 | 1.1292 |  18.63 KB |        1.97 |
| DirectRefitCall_Baseline    | 10,642.967 μs |  1,870.6824 μs |   102.5384 μs | 1.000 |    0.00 |    3 |      - |   9.45 KB |        1.00 |
| DirectRefitCall_Batch10     | 20,842.684 μs | 33,069.8933 μs | 1,812.6724 μs | 1.958 |    0.15 |    4 |      - |   95.5 KB |       10.11 |
| DirectRefitCall_Sequential5 | 56,001.779 μs | 25,263.9844 μs | 1,384.8042 μs | 5.262 |    0.12 |    5 |      - |  45.96 KB |        4.87 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
