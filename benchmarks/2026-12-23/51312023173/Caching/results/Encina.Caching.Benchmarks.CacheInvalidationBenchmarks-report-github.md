```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.49GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.2 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  40.69 μs |  1.953 μs | 0.107 μs |  1.00 |    0.00 | 0.6714 |  17.42 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  65.43 μs | 66.031 μs | 3.619 μs |  1.61 |    0.08 | 0.7324 |   19.3 KB |        1.11 |
| Invalidation_SequentialCommands | 424.16 μs | 23.605 μs | 1.294 μs | 10.43 |    0.04 | 6.8359 | 172.08 KB |        9.88 |
