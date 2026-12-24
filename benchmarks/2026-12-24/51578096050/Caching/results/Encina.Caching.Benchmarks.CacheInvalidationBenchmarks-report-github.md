```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.04GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.07 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  25.43 μs |   3.320 μs |  0.182 μs |  1.00 |    0.00 | 0.1831 |  17.14 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  53.63 μs |  87.271 μs |  4.784 μs |  2.11 |    0.16 | 0.1831 |  19.83 KB |        1.16 |
| Invalidation_SequentialCommands | 297.77 μs | 198.766 μs | 10.895 μs | 11.71 |    0.38 | 1.9531 |  172.1 KB |       10.04 |
