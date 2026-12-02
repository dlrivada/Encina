```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.99 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.283 μs |   0.2344 μs |  0.0128 μs |     1.00 |    0.00 |    1 | 0.1106 |   1.82 KB |        1.00 |
| StandardResilience_Success                    |     3.279 μs |   0.6827 μs |  0.0374 μs |     2.56 |    0.03 |    2 | 0.1297 |   2.13 KB |        1.17 |
| StandardResilience_MultipleSequentialRequests |    32.781 μs |   7.7713 μs |  0.4260 μs |    25.55 |    0.36 |    3 | 1.2207 |  20.15 KB |       11.07 |
| StandardResilience_ConcurrentRequests         |    33.311 μs |   2.3535 μs |  0.1290 μs |    25.96 |    0.24 |    3 | 1.2817 |   21.6 KB |       11.87 |
| StandardResilience_WithRetry                  | 1,706.368 μs | 371.1268 μs | 20.3427 μs | 1,329.94 |   17.92 |    4 | 3.9063 |  72.96 KB |       40.08 |
