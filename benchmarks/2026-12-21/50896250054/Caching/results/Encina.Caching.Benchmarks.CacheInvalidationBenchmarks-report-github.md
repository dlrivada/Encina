```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.08 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  45.15 μs |  2.434 μs | 0.133 μs |  1.00 |    0.00 |  1.0376 |  17.02 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  72.19 μs | 36.617 μs | 2.007 μs |  1.60 |    0.04 |  1.0986 |  19.32 KB |        1.14 |
| Invalidation_SequentialCommands | 420.28 μs |  3.059 μs | 0.168 μs |  9.31 |    0.02 | 10.2539 | 172.09 KB |       10.11 |
