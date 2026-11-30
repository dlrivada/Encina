```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.99 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  38.99 μs |  5.599 μs | 0.307 μs |  1.00 |    0.00 |  1.0376 |  17.11 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  57.91 μs | 70.639 μs | 3.872 μs |  1.49 |    0.09 |  1.1597 |  19.59 KB |        1.15 |
| Invalidation_SequentialCommands | 405.24 μs | 24.800 μs | 1.359 μs | 10.39 |    0.08 | 10.2539 |  171.7 KB |       10.03 |
