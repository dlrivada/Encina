```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                      | Mean       | Error     | StdDev    | Median     | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |-----------:|----------:|----------:|-----------:|------:|--------:|-----:|-------:|----------:|------------:|
| DirectRefitCall_Baseline    |   6.892 μs | 0.0201 μs | 0.0288 μs |   6.891 μs |  1.00 |    0.00 |    1 | 0.2518 |   4.16 KB |        1.00 |
| EncinaRefitCall             |  13.485 μs | 0.4354 μs | 0.6382 μs |  13.000 μs |  1.96 |    0.09 |    2 | 0.4120 |   6.78 KB |        1.63 |
| DirectRefitCall_Sequential5 |  35.943 μs | 1.0058 μs | 1.4742 μs |  36.896 μs |  5.21 |    0.21 |    3 | 1.2207 |  20.71 KB |        4.97 |
| EncinaRefitCall_Sequential5 |  68.408 μs | 2.2568 μs | 3.3080 μs |  71.188 μs |  9.93 |    0.47 |    4 | 1.9531 |   33.8 KB |        8.12 |
| DirectRefitCall_Batch10     |  69.939 μs | 0.5801 μs | 0.8682 μs |  69.947 μs | 10.15 |    0.13 |    4 | 2.4414 |  41.73 KB |       10.02 |
| EncinaRefitCall_Batch10     | 154.504 μs | 4.9155 μs | 7.3572 μs | 154.722 μs | 22.42 |    1.05 |    5 | 4.1504 |  68.75 KB |       16.51 |
