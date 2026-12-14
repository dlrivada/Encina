```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.83GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|-----------:|----------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  36.73 μs |   1.418 μs |  0.078 μs |  1.00 |    0.00 |  1.0376 |  17.31 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  56.41 μs |  37.317 μs |  2.045 μs |  1.54 |    0.05 |  1.1597 |  19.27 KB |        1.11 |
| Invalidation_SequentialCommands | 401.27 μs | 346.298 μs | 18.982 μs | 10.92 |    0.45 | 10.2539 | 172.09 KB |        9.94 |
