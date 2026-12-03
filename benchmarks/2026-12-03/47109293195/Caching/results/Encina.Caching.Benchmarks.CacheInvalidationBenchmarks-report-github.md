```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.01 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  29.32 μs |  0.742 μs | 0.041 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.25 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  42.03 μs | 19.549 μs | 1.072 μs |  1.43 |    0.03 |  1.1597 |      - |   19.7 KB |        1.14 |
| Invalidation_SequentialCommands | 301.09 μs | 52.131 μs | 2.857 μs | 10.27 |    0.09 | 10.2539 |      - | 172.08 KB |        9.98 |
