```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.74 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  39.97 μs |  3.936 μs | 0.216 μs |  1.00 |    0.00 |  1.0376 |  17.29 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  81.57 μs | 48.552 μs | 2.661 μs |  2.04 |    0.06 |  1.0986 |  19.53 KB |        1.13 |
| Invalidation_SequentialCommands | 426.08 μs | 49.172 μs | 2.695 μs | 10.66 |    0.08 | 10.2539 | 172.08 KB |        9.95 |
