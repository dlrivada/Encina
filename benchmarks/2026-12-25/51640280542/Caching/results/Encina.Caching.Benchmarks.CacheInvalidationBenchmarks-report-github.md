```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  41.05 μs |  2.483 μs | 0.136 μs |  1.00 |    0.00 |  1.0376 |  17.48 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  74.76 μs | 94.102 μs | 5.158 μs |  1.82 |    0.11 |  1.0986 |  19.27 KB |        1.10 |
| Invalidation_SequentialCommands | 422.86 μs | 12.607 μs | 0.691 μs | 10.30 |    0.03 | 10.2539 | 172.09 KB |        9.85 |
