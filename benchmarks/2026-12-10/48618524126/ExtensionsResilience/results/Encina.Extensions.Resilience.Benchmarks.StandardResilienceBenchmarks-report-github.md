```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.58 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.568 μs |   0.2744 μs |  0.0150 μs |     1.00 |    0.00 |    1 | 0.1030 |    1.7 KB |        1.00 |
| StandardResilience_Success                    |     4.070 μs |   0.1860 μs |  0.0102 μs |     2.60 |    0.02 |    2 | 0.1221 |      2 KB |        1.18 |
| StandardResilience_ConcurrentRequests         |    42.037 μs |   0.6698 μs |  0.0367 μs |    26.81 |    0.22 |    3 | 1.2207 |  20.66 KB |       12.19 |
| StandardResilience_MultipleSequentialRequests |    42.071 μs |   7.1250 μs |  0.3905 μs |    26.83 |    0.31 |    3 | 1.1597 |  19.21 KB |       11.33 |
| StandardResilience_WithRetry                  | 1,780.009 μs | 350.1537 μs | 19.1931 μs | 1,135.03 |   14.22 |    4 | 3.9063 |  69.99 KB |       41.28 |
