```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.41 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|---------:|---------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  | 1,095.8 μs | 645.2 μs | 35.37 μs |  1.00 |    0.00 |  17.56 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 |   975.8 μs | 153.5 μs |  8.41 μs |  0.89 |    0.03 | 125.56 KB |        7.15 |
