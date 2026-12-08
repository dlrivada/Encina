```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.13 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error    | StdDev   | Ratio | Allocated | Alloc Ratio |
|--------------------------------- |---------:|---------:|---------:|------:|----------:|------------:|
| AddAsync_Single                  | 999.9 μs | 136.6 μs |  7.49 μs |  1.00 |  17.78 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 723.9 μs | 252.3 μs | 13.83 μs |  0.72 |  64.04 KB |        3.60 |
