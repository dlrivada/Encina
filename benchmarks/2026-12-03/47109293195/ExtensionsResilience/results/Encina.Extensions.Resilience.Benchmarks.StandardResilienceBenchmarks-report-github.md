```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.75 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error         | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|--------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.408 μs |     0.0659 μs |  0.0036 μs |     1.00 |    0.00 |    1 | 0.0210 |   1.82 KB |        1.00 |
| StandardResilience_Success                    |     3.359 μs |     0.0867 μs |  0.0048 μs |     2.39 |    0.01 |    2 | 0.0229 |   2.13 KB |        1.17 |
| StandardResilience_MultipleSequentialRequests |    33.018 μs |     0.1767 μs |  0.0097 μs |    23.46 |    0.05 |    3 | 0.2441 |  20.15 KB |       11.07 |
| StandardResilience_ConcurrentRequests         |    33.363 μs |     3.4746 μs |  0.1905 μs |    23.70 |    0.13 |    3 | 0.2441 |   21.6 KB |       11.87 |
| StandardResilience_WithRetry                  | 1,846.994 μs | 1,369.5811 μs | 75.0714 μs | 1,312.11 |   46.28 |    4 |      - |  72.91 KB |       40.05 |
