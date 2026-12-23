```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 8.07 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  | 597.0 μs | 230.84 μs | 12.65 μs |  1.00 |    0.00 |  17.68 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 706.1 μs |  60.51 μs |  3.32 μs |  1.18 |    0.02 |  63.94 KB |        3.62 |
