```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  29.21 μs |  2.895 μs | 0.159 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.25 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  45.84 μs | 28.741 μs | 1.575 μs |  1.57 |    0.05 |  1.1597 | 0.0610 |   19.4 KB |        1.12 |
| Invalidation_SequentialCommands | 299.46 μs | 15.995 μs | 0.877 μs | 10.25 |    0.05 | 10.2539 |      - | 172.09 KB |        9.98 |
