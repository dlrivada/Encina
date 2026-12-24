```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.71GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.08 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean      | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |----------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| DirectRefitCall_Baseline    |  16.01 μs |  4.755 μs | 0.261 μs |  1.00 |    0.00 |    1 | 0.2441 |   4.16 KB |        1.00 |
| EncinaRefitCall             |  41.09 μs |  3.872 μs | 0.212 μs |  2.57 |    0.04 |    2 | 0.3662 |   6.78 KB |        1.63 |
| DirectRefitCall_Sequential5 |  74.85 μs |  4.972 μs | 0.273 μs |  4.68 |    0.07 |    3 | 1.2207 |  20.71 KB |        4.97 |
| DirectRefitCall_Batch10     | 155.56 μs |  3.345 μs | 0.183 μs |  9.72 |    0.14 |    4 | 2.4414 |  41.73 KB |       10.02 |
| EncinaRefitCall_Sequential5 | 203.73 μs | 16.764 μs | 0.919 μs | 12.73 |    0.19 |    5 | 1.9531 |   33.8 KB |        8.12 |
| EncinaRefitCall_Batch10     | 459.06 μs | 96.800 μs | 5.306 μs | 28.69 |    0.50 |    6 | 3.9063 |  68.75 KB |       16.51 |
