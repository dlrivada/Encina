```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.235 μs |   0.3478 μs |  0.0191 μs |     1.00 |    0.00 |    1 | 0.1030 |    1.7 KB |        1.00 |
| StandardResilience_Success                    |     3.308 μs |   0.1135 μs |  0.0062 μs |     2.68 |    0.04 |    2 | 0.1221 |      2 KB |        1.18 |
| StandardResilience_MultipleSequentialRequests |    31.254 μs |   5.7067 μs |  0.3128 μs |    25.30 |    0.40 |    3 | 1.1597 |  19.21 KB |       11.33 |
| StandardResilience_ConcurrentRequests         |    32.602 μs |   8.2381 μs |  0.4516 μs |    26.39 |    0.47 |    3 | 1.2207 |  20.66 KB |       12.19 |
| StandardResilience_WithRetry                  | 1,698.826 μs | 916.1723 μs | 50.2185 μs | 1,375.33 |   39.66 |    4 | 3.9063 |  69.95 KB |       41.26 |
