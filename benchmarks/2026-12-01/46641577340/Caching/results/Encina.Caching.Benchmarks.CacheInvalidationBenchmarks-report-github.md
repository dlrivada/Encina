```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.92GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.98 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  36.48 μs |  4.064 μs | 0.223 μs |  1.00 |    0.00 | 0.1831 |   17.1 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  82.23 μs | 17.654 μs | 0.968 μs |  2.25 |    0.03 | 0.1221 |  19.28 KB |        1.13 |
| Invalidation_SequentialCommands | 367.65 μs | 27.667 μs | 1.517 μs | 10.08 |    0.06 | 1.9531 | 172.09 KB |       10.06 |
