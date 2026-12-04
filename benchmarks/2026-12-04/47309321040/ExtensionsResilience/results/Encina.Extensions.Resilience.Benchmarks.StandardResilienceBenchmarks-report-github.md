```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.9 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error         | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|--------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     2.464 μs |     0.3039 μs |  0.0167 μs |   1.00 |    0.00 |    1 | 0.1106 |   1.82 KB |        1.00 |
| StandardResilience_Success                    |     6.029 μs |     0.3116 μs |  0.0171 μs |   2.45 |    0.02 |    2 | 0.1297 |   2.13 KB |        1.17 |
| StandardResilience_MultipleSequentialRequests |    59.566 μs |     3.4227 μs |  0.1876 μs |  24.18 |    0.16 |    3 | 1.2207 |  20.15 KB |       11.07 |
| StandardResilience_ConcurrentRequests         |    65.065 μs |     2.1079 μs |  0.1155 μs |  26.41 |    0.16 |    3 | 1.2207 |   21.6 KB |       11.87 |
| StandardResilience_WithRetry                  | 1,822.383 μs | 1,320.8473 μs | 72.4001 μs | 739.76 |   25.82 |    4 | 1.9531 |  50.49 KB |       27.73 |
