```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.93 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  28.08 μs |  3.721 μs | 0.204 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.45 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  42.22 μs | 17.630 μs | 0.966 μs |  1.50 |    0.03 |  1.1597 |      - |  19.42 KB |        1.11 |
| Invalidation_SequentialCommands | 294.64 μs | 33.960 μs | 1.861 μs | 10.49 |    0.09 | 10.2539 |      - | 172.09 KB |        9.86 |
