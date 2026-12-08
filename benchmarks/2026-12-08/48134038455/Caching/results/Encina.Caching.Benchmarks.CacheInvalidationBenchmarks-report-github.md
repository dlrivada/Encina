```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.58 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  28.74 μs |  0.530 μs | 0.029 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |   17.4 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  44.94 μs | 17.146 μs | 0.940 μs |  1.56 |    0.03 |  1.1597 |      - |  19.27 KB |        1.11 |
| Invalidation_SequentialCommands | 300.45 μs | 16.687 μs | 0.915 μs | 10.45 |    0.03 | 10.2539 |      - | 172.09 KB |        9.89 |
