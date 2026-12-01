```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.01 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|---------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  22.10 μs | 10.84 μs | 0.594 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.24 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  31.38 μs | 29.24 μs | 1.603 μs |  1.42 |    0.07 |  1.1597 |      - |  19.81 KB |        1.15 |
| Invalidation_SequentialCommands | 223.29 μs | 21.79 μs | 1.194 μs | 10.11 |    0.24 | 10.4980 | 0.2441 |  172.1 KB |        9.99 |
