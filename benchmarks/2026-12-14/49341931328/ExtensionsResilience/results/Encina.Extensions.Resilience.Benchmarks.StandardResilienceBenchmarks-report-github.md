```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     2.097 μs |   0.1270 μs |  0.0070 μs |   1.00 |    0.00 |    1 | 0.0687 |    1.7 KB |        1.00 |
| StandardResilience_Success                    |     6.269 μs |   3.0668 μs |  0.1681 μs |   2.99 |    0.07 |    2 | 0.0763 |      2 KB |        1.18 |
| StandardResilience_MultipleSequentialRequests |    60.726 μs |   9.0987 μs |  0.4987 μs |  28.96 |    0.22 |    3 | 0.7324 |  19.21 KB |       11.33 |
| StandardResilience_ConcurrentRequests         |    65.624 μs |   3.2603 μs |  0.1787 μs |  31.30 |    0.12 |    3 | 0.7324 |  20.66 KB |       12.19 |
| StandardResilience_WithRetry                  | 1,863.787 μs | 642.3021 μs | 35.2067 μs | 888.89 |   14.76 |    4 |      - |  46.43 KB |       27.39 |
