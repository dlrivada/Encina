```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  27.01 μs |  0.456 μs | 0.025 μs |  1.00 |    0.00 | 0.1831 |   17.2 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  35.83 μs |  1.677 μs | 0.092 μs |  1.33 |    0.00 | 0.1831 |  19.35 KB |        1.12 |
| Invalidation_SequentialCommands | 280.07 μs | 12.328 μs | 0.676 μs | 10.37 |    0.02 | 1.9531 |  172.1 KB |       10.00 |
