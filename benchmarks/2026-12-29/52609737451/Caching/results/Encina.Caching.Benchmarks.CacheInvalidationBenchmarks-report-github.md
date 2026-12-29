```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  41.81 μs |  3.475 μs | 0.190 μs |  1.00 |    0.00 |  1.0376 |  17.28 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  72.80 μs | 67.994 μs | 3.727 μs |  1.74 |    0.08 |  1.0986 |  19.77 KB |        1.14 |
| Invalidation_SequentialCommands | 427.89 μs | 30.524 μs | 1.673 μs | 10.23 |    0.05 | 10.2539 | 172.08 KB |        9.96 |
