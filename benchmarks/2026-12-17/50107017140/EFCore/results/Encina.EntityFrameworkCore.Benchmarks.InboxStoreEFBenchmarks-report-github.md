```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error       | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|------------:|----------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   256.7 μs |   111.82 μs |   6.13 μs |  1.06 |    0.10 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 8,712.9 μs | 1,948.79 μs | 106.82 μs | 36.07 |    3.42 | 2184.19 KB |       68.93 |
| AddAsync                |   137.7 μs |    74.16 μs |   4.07 μs |  0.57 |    0.06 |   23.42 KB |        0.74 |
| GetMessageAsync         |   243.6 μs |   508.63 μs |  27.88 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
