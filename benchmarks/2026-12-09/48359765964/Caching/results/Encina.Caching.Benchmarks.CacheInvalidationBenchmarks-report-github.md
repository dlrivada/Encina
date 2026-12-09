```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.05 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  37.04 μs |  0.687 μs | 0.038 μs |  1.00 |    0.00 |  1.0376 |  17.26 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  51.84 μs | 46.510 μs | 2.549 μs |  1.40 |    0.06 |  1.1597 |  19.21 KB |        1.11 |
| Invalidation_SequentialCommands | 389.67 μs |  7.754 μs | 0.425 μs | 10.52 |    0.01 | 10.2539 | 172.08 KB |        9.97 |
