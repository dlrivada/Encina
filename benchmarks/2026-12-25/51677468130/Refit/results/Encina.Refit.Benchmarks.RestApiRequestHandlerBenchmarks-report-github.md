```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.02 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                      | Mean       | Error     | StdDev    | Median    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------- |-----------:|----------:|----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| DirectRefitCall_Baseline    |   5.559 μs | 0.0564 μs | 0.0844 μs |  5.564 μs |  1.00 |    0.00 |    1 | 0.0458 |   4.16 KB |        1.00 |
| EncinaRefitCall             |   9.472 μs | 0.1158 μs | 0.1661 μs |  9.353 μs |  1.70 |    0.04 |    2 | 0.0763 |   6.78 KB |        1.63 |
| DirectRefitCall_Sequential5 |  28.267 μs | 0.0457 μs | 0.0684 μs | 28.250 μs |  5.09 |    0.08 |    3 | 0.2441 |  20.71 KB |        4.97 |
| EncinaRefitCall_Sequential5 |  48.139 μs | 0.2847 μs | 0.4173 μs | 48.413 μs |  8.66 |    0.15 |    4 | 0.3662 |   33.8 KB |        8.12 |
| DirectRefitCall_Batch10     |  56.356 μs | 0.3728 μs | 0.5464 μs | 56.718 μs | 10.14 |    0.18 |    5 | 0.4883 |  41.73 KB |       10.02 |
| EncinaRefitCall_Batch10     | 100.319 μs | 1.2690 μs | 1.8200 μs | 99.930 μs | 18.05 |    0.42 |    6 | 0.7324 |  68.75 KB |       16.51 |
