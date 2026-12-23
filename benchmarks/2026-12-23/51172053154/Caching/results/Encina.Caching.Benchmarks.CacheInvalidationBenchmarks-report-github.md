```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error      | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|-----------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  41.14 μs |   2.895 μs | 0.159 μs |  1.00 |    0.00 |  1.0376 |  17.17 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  77.86 μs | 109.035 μs | 5.977 μs |  1.89 |    0.13 |  1.0986 |  19.31 KB |        1.12 |
| Invalidation_SequentialCommands | 429.29 μs |  25.666 μs | 1.407 μs | 10.43 |    0.05 | 10.2539 | 172.09 KB |       10.02 |
