```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  37.48 μs |  3.780 μs | 0.207 μs |  1.00 |    0.00 | 0.1831 |  16.98 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  79.45 μs | 43.004 μs | 2.357 μs |  2.12 |    0.06 | 0.1221 |  19.57 KB |        1.15 |
| Invalidation_SequentialCommands | 374.25 μs | 77.813 μs | 4.265 μs |  9.99 |    0.11 | 1.9531 | 172.09 KB |       10.13 |
