```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.07 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.222 μs |   0.1911 μs |  0.0105 μs |     1.00 |    0.00 |    1 | 0.1030 |    1.7 KB |        1.00 |
| StandardResilience_Success                    |     3.147 μs |   0.0747 μs |  0.0041 μs |     2.58 |    0.02 |    2 | 0.1221 |      2 KB |        1.18 |
| StandardResilience_MultipleSequentialRequests |    31.025 μs |   4.3661 μs |  0.2393 μs |    25.40 |    0.25 |    3 | 1.1597 |  19.21 KB |       11.33 |
| StandardResilience_ConcurrentRequests         |    32.941 μs |   7.8814 μs |  0.4320 μs |    26.97 |    0.37 |    3 | 1.2207 |  20.66 KB |       12.19 |
| StandardResilience_WithRetry                  | 1,671.102 μs | 897.4920 μs | 49.1946 μs | 1,367.99 |   36.33 |    4 | 1.9531 |  46.43 KB |       27.39 |
