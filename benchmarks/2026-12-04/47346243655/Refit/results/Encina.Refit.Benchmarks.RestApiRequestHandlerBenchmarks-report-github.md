```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.76 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      4.747 μs |      0.5548 μs |     0.0304 μs | 0.000 |    0.00 |    1 | 0.1068 |   8.78 KB |        0.95 |
| EncinaRefitCall_Batch10     |     15.606 μs |      8.3189 μs |     0.4560 μs | 0.001 |    0.00 |    2 | 0.2136 |  18.41 KB |        2.00 |
| DirectRefitCall_Baseline    | 13,625.017 μs | 16,718.1428 μs |   916.3778 μs | 1.000 |    0.00 |    3 |      - |    9.2 KB |        1.00 |
| DirectRefitCall_Batch10     | 19,704.037 μs | 63,733.3700 μs | 3,493.4411 μs | 1.451 |    0.24 |    4 |      - |  95.26 KB |       10.36 |
| DirectRefitCall_Sequential5 | 69,299.582 μs | 82,943.1083 μs | 4,546.3917 μs | 5.102 |    0.42 |    5 |      - |  53.23 KB |        5.79 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
