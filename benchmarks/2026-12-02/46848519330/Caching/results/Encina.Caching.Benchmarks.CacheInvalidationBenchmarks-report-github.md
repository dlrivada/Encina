```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.89 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  34.37 μs |  2.114 μs | 0.116 μs |  1.00 |    0.00 | 0.1831 |  17.23 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  78.80 μs | 30.494 μs | 1.671 μs |  2.29 |    0.04 | 0.1221 |   19.5 KB |        1.13 |
| Invalidation_SequentialCommands | 358.00 μs | 36.070 μs | 1.977 μs | 10.42 |    0.06 | 1.9531 | 172.09 KB |        9.99 |
