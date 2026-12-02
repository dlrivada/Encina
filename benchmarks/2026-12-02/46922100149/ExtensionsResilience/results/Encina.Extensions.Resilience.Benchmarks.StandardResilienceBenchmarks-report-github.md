```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.92 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.241 μs |   0.7703 μs |  0.0422 μs |     1.00 |    0.00 |    1 | 0.1106 |   1.82 KB |        1.00 |
| StandardResilience_Success                    |     3.131 μs |   1.0973 μs |  0.0601 μs |     2.53 |    0.09 |    2 | 0.1297 |   2.13 KB |        1.17 |
| StandardResilience_MultipleSequentialRequests |    31.238 μs |   8.4377 μs |  0.4625 μs |    25.20 |    0.81 |    3 | 1.2207 |  20.15 KB |       11.07 |
| StandardResilience_ConcurrentRequests         |    32.293 μs |  22.9343 μs |  1.2571 μs |    26.05 |    1.16 |    3 | 1.2817 |   21.6 KB |       11.87 |
| StandardResilience_WithRetry                  | 1,708.083 μs | 486.3942 μs | 26.6609 μs | 1,377.94 |   44.44 |    4 | 3.9063 |  71.96 KB |       39.53 |
