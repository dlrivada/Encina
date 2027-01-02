```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.383 μs |   0.0423 μs |  0.0023 μs |     1.00 |    0.00 |    1 | 0.0191 |    1.7 KB |        1.00 |
| StandardResilience_Success                    |     3.146 μs |   0.2577 μs |  0.0141 μs |     2.28 |    0.01 |    2 | 0.0229 |      2 KB |        1.18 |
| StandardResilience_MultipleSequentialRequests |    30.966 μs |   1.6126 μs |  0.0884 μs |    22.40 |    0.06 |    3 | 0.1831 |  19.21 KB |       11.33 |
| StandardResilience_ConcurrentRequests         |    31.571 μs |   1.1557 μs |  0.0633 μs |    22.84 |    0.05 |    3 | 0.2441 |  20.66 KB |       12.19 |
| StandardResilience_WithRetry                  | 1,805.276 μs | 885.0435 μs | 48.5122 μs | 1,305.75 |   30.45 |    4 |      - |  70.26 KB |       41.44 |
