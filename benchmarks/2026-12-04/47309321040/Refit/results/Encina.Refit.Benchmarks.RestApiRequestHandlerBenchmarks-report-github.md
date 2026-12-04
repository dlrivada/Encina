```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.73 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      4.755 μs |       1.539 μs |     0.0844 μs | 0.000 |    0.00 |    1 | 0.1068 |   8.78 KB |        0.95 |
| EncinaRefitCall_Batch10     |     15.152 μs |       1.116 μs |     0.0612 μs | 0.001 |    0.00 |    2 | 0.2136 |  18.41 KB |        2.00 |
| DirectRefitCall_Baseline    | 11,204.610 μs |   4,583.698 μs |   251.2479 μs | 1.000 |    0.00 |    3 |      - |    9.2 KB |        1.00 |
| DirectRefitCall_Batch10     | 15,927.276 μs |  38,517.908 μs | 2,111.2965 μs | 1.422 |    0.17 |    4 |      - |  95.34 KB |       10.37 |
| DirectRefitCall_Sequential5 | 63,874.100 μs | 161,753.962 μs | 8,866.2805 μs | 5.703 |    0.69 |    5 |      - |  45.96 KB |        5.00 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
