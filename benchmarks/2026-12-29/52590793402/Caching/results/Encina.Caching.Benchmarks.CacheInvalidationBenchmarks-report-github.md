```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  41.68 μs |  3.404 μs | 0.187 μs |  1.00 |    0.00 |  1.0376 |  17.18 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  78.30 μs | 42.192 μs | 2.313 μs |  1.88 |    0.05 |  1.0986 |  19.33 KB |        1.13 |
| Invalidation_SequentialCommands | 423.84 μs | 25.280 μs | 1.386 μs | 10.17 |    0.05 | 10.2539 | 172.08 KB |       10.02 |
