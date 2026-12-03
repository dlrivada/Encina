```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.94 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     2.427 μs |   0.0567 μs |  0.0031 μs |   1.00 |    0.00 |    1 | 0.1106 |   1.82 KB |        1.00 |
| StandardResilience_Success                    |     5.986 μs |   0.4724 μs |  0.0259 μs |   2.47 |    0.01 |    2 | 0.1297 |   2.13 KB |        1.17 |
| StandardResilience_MultipleSequentialRequests |    57.258 μs |   3.8094 μs |  0.2088 μs |  23.60 |    0.08 |    3 | 1.2207 |  20.15 KB |       11.07 |
| StandardResilience_ConcurrentRequests         |    63.338 μs |  15.3775 μs |  0.8429 μs |  26.10 |    0.30 |    3 | 1.2207 |   21.6 KB |       11.87 |
| StandardResilience_WithRetry                  | 1,883.754 μs | 494.6349 μs | 27.1126 μs | 776.26 |    9.71 |    4 | 1.9531 |  50.47 KB |       27.73 |
