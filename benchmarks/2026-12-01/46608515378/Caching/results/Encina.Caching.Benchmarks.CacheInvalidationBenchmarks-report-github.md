```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.04 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  26.06 μs |  1.781 μs | 0.098 μs |  1.00 |    0.00 |  1.0681 | 0.0305 |  17.52 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  45.07 μs | 39.829 μs | 2.183 μs |  1.73 |    0.07 |  1.1597 |      - |   19.4 KB |        1.11 |
| Invalidation_SequentialCommands | 285.91 μs |  7.678 μs | 0.421 μs | 10.97 |    0.04 | 10.2539 |      - | 171.72 KB |        9.80 |
