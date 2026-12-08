```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.09 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  21.50 μs |  9.920 μs | 0.544 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.33 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  33.24 μs | 20.834 μs | 1.142 μs |  1.55 |    0.06 |  1.1597 |      - |  19.54 KB |        1.13 |
| Invalidation_SequentialCommands | 219.95 μs | 41.860 μs | 2.295 μs | 10.23 |    0.24 | 10.4980 | 0.2441 | 172.11 KB |        9.93 |
