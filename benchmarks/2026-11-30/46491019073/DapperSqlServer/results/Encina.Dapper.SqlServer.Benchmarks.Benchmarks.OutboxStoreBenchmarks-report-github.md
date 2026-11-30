```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 8.61 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  | 630.6 μs | 198.4 μs | 10.87 μs |  1.00 |    0.00 |  17.73 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 732.5 μs | 221.8 μs | 12.16 μs |  1.16 |    0.02 |  63.96 KB |        3.61 |
