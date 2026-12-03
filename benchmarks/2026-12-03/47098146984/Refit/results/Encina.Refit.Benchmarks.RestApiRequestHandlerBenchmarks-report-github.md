```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.07GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.63 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean          | Error          | StdDev        | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |--------------:|---------------:|--------------:|------:|--------:|-----:|-------:|----------:|------------:|
| EncinaRefitCall             |            NA |             NA |            NA |     ? |       ? |    ? |     NA |        NA |           ? |
| EncinaRefitCall_Sequential5 |      4.978 μs |       1.409 μs |     0.0772 μs | 0.000 |    0.00 |    1 | 0.1068 |   8.78 KB |        0.81 |
| EncinaRefitCall_Batch10     |     15.207 μs |       6.736 μs |     0.3692 μs | 0.001 |    0.00 |    2 | 0.2136 |   18.4 KB |        1.70 |
| DirectRefitCall_Baseline    | 15,527.990 μs |   6,170.288 μs |   338.2143 μs | 1.000 |    0.00 |    3 |      - |  10.81 KB |        1.00 |
| DirectRefitCall_Batch10     | 23,596.658 μs | 107,088.768 μs | 5,869.8967 μs | 1.520 |    0.33 |    4 |      - |  95.64 KB |        8.85 |
| DirectRefitCall_Sequential5 | 78,824.615 μs |  32,075.666 μs | 1,758.1755 μs | 5.078 |    0.14 |    5 |      - |  46.39 KB |        4.29 |

Benchmarks with issues:
  RestApiRequestHandlerBenchmarks.EncinaRefitCall: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
