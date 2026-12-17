```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  27.26 μs |  0.786 μs | 0.043 μs |  1.00 |    0.00 | 0.1831 |  17.12 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  34.45 μs |  3.991 μs | 0.219 μs |  1.26 |    0.01 | 0.1831 |  19.84 KB |        1.16 |
| Invalidation_SequentialCommands | 278.85 μs | 16.107 μs | 0.883 μs | 10.23 |    0.03 | 1.9531 | 172.09 KB |       10.05 |
