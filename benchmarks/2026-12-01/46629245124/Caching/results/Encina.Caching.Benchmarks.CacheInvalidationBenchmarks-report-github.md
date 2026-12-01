```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.93 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  42.73 μs |  1.489 μs | 0.082 μs |  1.00 |    0.00 |  1.0376 |  17.08 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  76.70 μs | 28.759 μs | 1.576 μs |  1.80 |    0.03 |  1.0986 |  19.42 KB |        1.14 |
| Invalidation_SequentialCommands | 427.83 μs | 24.585 μs | 1.348 μs | 10.01 |    0.03 | 10.2539 | 172.08 KB |       10.08 |
