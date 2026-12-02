```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.93 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     2.302 μs |   0.0512 μs |  0.0028 μs |   1.00 |    0.00 |    1 | 0.0725 |   1.82 KB |        1.00 |
| StandardResilience_Success                    |     6.282 μs |   0.8412 μs |  0.0461 μs |   2.73 |    0.02 |    2 | 0.0839 |   2.13 KB |        1.17 |
| StandardResilience_MultipleSequentialRequests |    63.239 μs |  10.3390 μs |  0.5667 μs |  27.47 |    0.22 |    3 | 0.7324 |  20.15 KB |       11.07 |
| StandardResilience_ConcurrentRequests         |    67.310 μs |   6.7707 μs |  0.3711 μs |  29.24 |    0.14 |    3 | 0.8545 |   21.6 KB |       11.87 |
| StandardResilience_WithRetry                  | 1,867.503 μs | 749.9451 μs | 41.1070 μs | 811.29 |   15.49 |    4 | 1.9531 |  72.11 KB |       39.61 |
