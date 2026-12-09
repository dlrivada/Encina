```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.54 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  20.40 μs |  1.614 μs | 0.088 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.15 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  28.31 μs |  7.800 μs | 0.428 μs |  1.39 |    0.02 |  1.1597 |      - |  19.52 KB |        1.14 |
| Invalidation_SequentialCommands | 207.57 μs | 13.314 μs | 0.730 μs | 10.18 |    0.05 | 10.4980 | 0.2441 |  172.1 KB |       10.04 |
