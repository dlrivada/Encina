```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.03 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  21.69 μs |  6.225 μs | 0.341 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.19 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  31.62 μs | 33.875 μs | 1.857 μs |  1.46 |    0.08 |  1.1597 | 0.0610 |  19.45 KB |        1.13 |
| Invalidation_SequentialCommands | 224.93 μs | 23.342 μs | 1.279 μs | 10.37 |    0.15 | 10.4980 | 0.2441 | 172.11 KB |       10.01 |
