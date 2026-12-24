```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | Mean      | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |----------:|-----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| DirectRefitCall_Baseline    |  4.351 μs |  0.8228 μs | 0.0451 μs |  1.00 |    0.00 |    1 | 0.2518 |   4.16 KB |        1.00 |
| EncinaRefitCall             |  7.029 μs |  5.7124 μs | 0.3131 μs |  1.62 |    0.06 |    2 | 0.4120 |   6.78 KB |        1.63 |
| DirectRefitCall_Sequential5 | 22.038 μs |  5.1183 μs | 0.2805 μs |  5.07 |    0.07 |    3 | 1.2512 |  20.71 KB |        4.97 |
| EncinaRefitCall_Sequential5 | 35.335 μs |  3.7316 μs | 0.2045 μs |  8.12 |    0.08 |    4 | 2.0142 |   33.8 KB |        8.12 |
| DirectRefitCall_Batch10     | 44.036 μs |  8.8162 μs | 0.4832 μs | 10.12 |    0.13 |    5 | 2.5024 |  41.73 KB |       10.02 |
| EncinaRefitCall_Batch10     | 75.207 μs | 29.5792 μs | 1.6213 μs | 17.29 |    0.36 |    6 | 4.1504 |  68.75 KB |       16.51 |
