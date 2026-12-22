```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.78GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  41.33 μs |  1.191 μs | 0.065 μs |  1.00 |    0.00 | 0.6714 |  17.09 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  69.24 μs | 33.717 μs | 1.848 μs |  1.68 |    0.04 | 0.7324 |  19.33 KB |        1.13 |
| Invalidation_SequentialCommands | 418.87 μs | 27.218 μs | 1.492 μs | 10.13 |    0.03 | 6.8359 | 172.08 KB |       10.07 |
