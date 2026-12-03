```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.95 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  19.34 μs |  2.409 μs | 0.132 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.33 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  32.65 μs | 31.124 μs | 1.706 μs |  1.69 |    0.08 |  1.1597 | 0.0305 |  19.15 KB |        1.11 |
| Invalidation_SequentialCommands | 201.02 μs | 32.328 μs | 1.772 μs | 10.39 |    0.10 | 10.4980 | 0.2441 |  172.1 KB |        9.93 |
