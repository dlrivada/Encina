```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.33 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  27.18 μs |  0.622 μs | 0.034 μs |  1.00 |    0.00 | 0.1831 |  17.23 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  35.77 μs |  2.775 μs | 0.152 μs |  1.32 |    0.01 | 0.1831 |  19.56 KB |        1.13 |
| Invalidation_SequentialCommands | 277.78 μs | 10.924 μs | 0.599 μs | 10.22 |    0.02 | 1.9531 | 172.09 KB |        9.99 |
