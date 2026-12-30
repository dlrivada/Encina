```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.92GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| DirectRefitCall_Baseline    |   5.142 μs |  0.3793 μs | 0.0208 μs |  1.00 |    0.00 |    1 | 0.0458 |   4.16 KB |        1.00 |
| EncinaRefitCall             |  10.004 μs |  6.9188 μs | 0.3792 μs |  1.95 |    0.06 |    2 | 0.0763 |   6.78 KB |        1.63 |
| DirectRefitCall_Sequential5 |  26.146 μs |  1.6387 μs | 0.0898 μs |  5.08 |    0.02 |    3 | 0.2441 |  20.71 KB |        4.97 |
| EncinaRefitCall_Sequential5 |  46.165 μs | 49.5354 μs | 2.7152 μs |  8.98 |    0.46 |    4 | 0.3662 |   33.8 KB |        8.12 |
| DirectRefitCall_Batch10     |  54.553 μs | 60.1877 μs | 3.2991 μs | 10.61 |    0.56 |    4 | 0.4883 |  41.73 KB |       10.02 |
| EncinaRefitCall_Batch10     | 123.204 μs | 27.2180 μs | 1.4919 μs | 23.96 |    0.26 |    5 | 0.7324 |  68.75 KB |       16.51 |
