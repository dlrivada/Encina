```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.75GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  37.98 μs |  0.437 μs | 0.024 μs |  1.00 |    0.00 |  1.0376 |  17.38 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  57.60 μs | 71.999 μs | 3.947 μs |  1.52 |    0.09 |  1.1597 |  19.49 KB |        1.12 |
| Invalidation_SequentialCommands | 410.61 μs | 43.411 μs | 2.380 μs | 10.81 |    0.05 | 10.2539 | 171.71 KB |        9.88 |
