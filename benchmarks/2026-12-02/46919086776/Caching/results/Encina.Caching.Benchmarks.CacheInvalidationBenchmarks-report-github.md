```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.98 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  42.86 μs |  28.90 μs | 1.584 μs |  1.00 |    0.00 |  1.0376 |  17.09 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  65.30 μs | 101.72 μs | 5.575 μs |  1.52 |    0.12 |  1.0986 |  19.51 KB |        1.14 |
| Invalidation_SequentialCommands | 418.71 μs |  17.47 μs | 0.957 μs |  9.78 |    0.31 | 10.2539 | 172.09 KB |       10.07 |
