```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 229.3 μs | 132.5 μs |  7.26 μs |  1.00 |    0.00 | 0.2441 |  20.78 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 619.4 μs | 262.5 μs | 14.39 μs |  2.70 |    0.09 | 0.9766 |  93.57 KB |        4.50 |
