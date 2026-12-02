```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.35GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.02 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  20.26 μs |  4.535 μs | 0.249 μs |  1.00 |    0.00 |  1.0681 | 0.0305 |  17.49 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  27.95 μs | 24.707 μs | 1.354 μs |  1.38 |    0.06 |  1.1902 | 0.0610 |   19.9 KB |        1.14 |
| Invalidation_SequentialCommands | 213.81 μs | 59.853 μs | 3.281 μs | 10.55 |    0.18 | 10.4980 | 0.2441 | 172.09 KB |        9.84 |
