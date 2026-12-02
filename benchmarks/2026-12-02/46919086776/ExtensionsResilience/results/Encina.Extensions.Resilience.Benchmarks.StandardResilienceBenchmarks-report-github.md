```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.99 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     2.374 μs |   0.2954 μs |  0.0162 μs |   1.00 |    0.00 |    1 | 0.1106 |   1.82 KB |        1.00 |
| StandardResilience_Success                    |     6.060 μs |   0.3573 μs |  0.0196 μs |   2.55 |    0.02 |    2 | 0.1297 |   2.13 KB |        1.17 |
| StandardResilience_MultipleSequentialRequests |    59.052 μs |   6.9121 μs |  0.3789 μs |  24.87 |    0.20 |    3 | 1.2207 |  20.15 KB |       11.07 |
| StandardResilience_ConcurrentRequests         |    62.424 μs |   4.7412 μs |  0.2599 μs |  26.29 |    0.18 |    3 | 1.2207 |   21.6 KB |       11.87 |
| StandardResilience_WithRetry                  | 1,857.381 μs | 996.0558 μs | 54.5972 μs | 782.31 |   20.44 |    4 | 1.9531 |  50.43 KB |       27.70 |
