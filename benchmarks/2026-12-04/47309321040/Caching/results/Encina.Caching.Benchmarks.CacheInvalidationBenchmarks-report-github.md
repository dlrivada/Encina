```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.01 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  28.95 μs |  0.296 μs | 0.016 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.34 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  43.26 μs | 15.589 μs | 0.854 μs |  1.49 |    0.03 |  1.1597 | 0.0610 |  19.45 KB |        1.12 |
| Invalidation_SequentialCommands | 301.62 μs | 16.132 μs | 0.884 μs | 10.42 |    0.03 | 10.2539 |      - | 172.09 KB |        9.93 |
