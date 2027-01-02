```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.07GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| DirectRefitCall_Baseline    |   4.948 μs |  0.2829 μs | 0.0155 μs |  1.00 |    0.00 |    1 | 0.0458 |   4.16 KB |        1.00 |
| EncinaRefitCall             |   8.522 μs |  3.3948 μs | 0.1861 μs |  1.72 |    0.03 |    2 | 0.0763 |   6.78 KB |        1.63 |
| DirectRefitCall_Sequential5 |  25.145 μs |  0.3818 μs | 0.0209 μs |  5.08 |    0.01 |    3 | 0.2441 |  20.71 KB |        4.97 |
| EncinaRefitCall_Sequential5 |  42.853 μs |  2.6633 μs | 0.1460 μs |  8.66 |    0.03 |    4 | 0.3662 |   33.8 KB |        8.12 |
| DirectRefitCall_Batch10     |  50.306 μs |  1.8981 μs | 0.1040 μs | 10.17 |    0.03 |    4 | 0.4883 |  41.73 KB |       10.02 |
| EncinaRefitCall_Batch10     | 114.444 μs | 22.6635 μs | 1.2423 μs | 23.13 |    0.23 |    5 | 0.7324 |  68.75 KB |       16.51 |
