```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.41GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  19.38 μs |  2.057 μs | 0.113 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.31 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  28.02 μs | 18.208 μs | 0.998 μs |  1.45 |    0.05 |  1.1902 | 0.0305 |  19.47 KB |        1.13 |
| Invalidation_SequentialCommands | 203.26 μs | 14.487 μs | 0.794 μs | 10.49 |    0.06 | 10.4980 | 0.2441 | 172.09 KB |        9.94 |
