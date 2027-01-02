```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean      | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |----------:|----------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| DirectRefitCall_Baseline    |  15.97 μs |  3.644 μs | 0.200 μs |  1.00 |    0.00 |    1 | 0.2441 |   4.16 KB |        1.00 |
| EncinaRefitCall             |  40.56 μs |  3.169 μs | 0.174 μs |  2.54 |    0.03 |    2 | 0.3662 |   6.78 KB |        1.63 |
| DirectRefitCall_Sequential5 |  77.21 μs |  6.842 μs | 0.375 μs |  4.84 |    0.06 |    3 | 1.2207 |  20.71 KB |        4.97 |
| DirectRefitCall_Batch10     | 151.01 μs | 11.688 μs | 0.641 μs |  9.46 |    0.11 |    4 | 2.4414 |  41.73 KB |       10.02 |
| EncinaRefitCall_Sequential5 | 204.64 μs |  3.062 μs | 0.168 μs | 12.82 |    0.14 |    5 | 1.9531 |   33.8 KB |        8.12 |
| EncinaRefitCall_Batch10     | 445.41 μs | 49.035 μs | 2.688 μs | 27.90 |    0.34 |    6 | 3.9063 |  68.75 KB |       16.51 |
