```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.96 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  37.10 μs |  4.932 μs | 0.270 μs |  1.00 |    0.00 |  1.0376 |  17.21 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  55.86 μs | 68.238 μs | 3.740 μs |  1.51 |    0.09 |  1.1597 |   19.4 KB |        1.13 |
| Invalidation_SequentialCommands | 378.96 μs | 29.520 μs | 1.618 μs | 10.21 |    0.07 | 10.2539 |  172.1 KB |       10.00 |
