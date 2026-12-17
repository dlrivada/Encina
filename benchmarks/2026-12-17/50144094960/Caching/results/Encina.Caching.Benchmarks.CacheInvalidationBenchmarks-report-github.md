```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  26.90 μs |  2.451 μs | 0.134 μs |  1.00 |    0.00 | 0.1831 |  17.16 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  35.57 μs |  1.733 μs | 0.095 μs |  1.32 |    0.01 | 0.1831 |  19.56 KB |        1.14 |
| Invalidation_SequentialCommands | 276.89 μs | 10.488 μs | 0.575 μs | 10.29 |    0.05 | 1.9531 | 172.11 KB |       10.03 |
