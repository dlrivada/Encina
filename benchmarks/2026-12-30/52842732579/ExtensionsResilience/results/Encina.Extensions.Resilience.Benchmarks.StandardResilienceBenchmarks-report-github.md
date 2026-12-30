```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.89GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     2.245 μs |   0.1048 μs |  0.0057 μs |   1.00 |    0.00 |    1 | 0.1030 |    1.7 KB |        1.00 |
| StandardResilience_Success                    |     6.169 μs |   0.4770 μs |  0.0261 μs |   2.75 |    0.01 |    2 | 0.1221 |      2 KB |        1.18 |
| StandardResilience_ConcurrentRequests         |    58.218 μs |   2.2012 μs |  0.1207 μs |  25.93 |    0.07 |    3 | 1.2207 |  20.66 KB |       12.19 |
| StandardResilience_MultipleSequentialRequests |    59.363 μs |   3.7509 μs |  0.2056 μs |  26.44 |    0.10 |    3 | 1.1597 |  19.21 KB |       11.33 |
| StandardResilience_WithRetry                  | 1,839.546 μs | 234.7791 μs | 12.8690 μs | 819.31 |    5.28 |    4 | 1.9531 |  46.42 KB |       27.38 |
