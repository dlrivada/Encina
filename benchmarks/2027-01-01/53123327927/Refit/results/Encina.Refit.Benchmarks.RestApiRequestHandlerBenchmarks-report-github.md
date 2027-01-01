```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| DirectRefitCall_Baseline    |   5.571 μs |  0.5168 μs | 0.0283 μs |  1.00 |    0.00 |    1 | 0.0458 |   4.16 KB |        1.00 |
| EncinaRefitCall             |   9.392 μs |  1.0687 μs | 0.0586 μs |  1.69 |    0.01 |    2 | 0.0763 |   6.78 KB |        1.63 |
| DirectRefitCall_Sequential5 |  27.352 μs |  1.7591 μs | 0.0964 μs |  4.91 |    0.03 |    3 | 0.2441 |  20.71 KB |        4.97 |
| EncinaRefitCall_Sequential5 |  47.617 μs |  7.3663 μs | 0.4038 μs |  8.55 |    0.07 |    4 | 0.3662 |   33.8 KB |        8.12 |
| DirectRefitCall_Batch10     |  56.172 μs |  6.3619 μs | 0.3487 μs | 10.08 |    0.07 |    4 | 0.4883 |  41.73 KB |       10.02 |
| EncinaRefitCall_Batch10     | 129.051 μs | 29.2159 μs | 1.6014 μs | 23.16 |    0.27 |    5 | 0.7324 |  68.75 KB |       16.51 |
