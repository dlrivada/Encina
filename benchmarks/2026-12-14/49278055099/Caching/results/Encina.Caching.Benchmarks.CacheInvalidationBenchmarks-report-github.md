```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error      | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|-----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  20.62 μs |   4.529 μs | 0.248 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.28 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  29.93 μs |  13.150 μs | 0.721 μs |  1.45 |    0.03 |  1.1597 | 0.1221 |  19.67 KB |        1.14 |
| Invalidation_SequentialCommands | 216.19 μs | 135.922 μs | 7.450 μs | 10.49 |    0.33 | 10.4980 | 0.2441 | 172.09 KB |        9.96 |
