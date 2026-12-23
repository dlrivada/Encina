```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.84GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error    | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|---------:|---------:|------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  26.33 μs | 0.261 μs | 0.014 μs |  1.00 | 0.1831 |  17.37 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  37.26 μs | 2.957 μs | 0.162 μs |  1.42 | 0.1831 |  19.15 KB |        1.10 |
| Invalidation_SequentialCommands | 275.18 μs | 3.970 μs | 0.218 μs | 10.45 | 1.9531 | 172.09 KB |        9.91 |
