```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.430 μs |   0.0419 μs |  0.0023 μs |     1.00 |    0.00 |    1 | 0.0210 |   1.82 KB |        1.00 |
| StandardResilience_Success                    |     3.352 μs |   0.1853 μs |  0.0102 μs |     2.34 |    0.01 |    2 | 0.0229 |   2.13 KB |        1.17 |
| StandardResilience_MultipleSequentialRequests |    32.847 μs |   3.3163 μs |  0.1818 μs |    22.97 |    0.11 |    3 | 0.2441 |  20.15 KB |       11.07 |
| StandardResilience_ConcurrentRequests         |    34.386 μs |   1.6303 μs |  0.0894 μs |    24.05 |    0.06 |    3 | 0.2441 |   21.6 KB |       11.87 |
| StandardResilience_WithRetry                  | 1,806.763 μs | 753.5373 μs | 41.3039 μs | 1,263.47 |   25.08 |    4 |      - |  50.43 KB |       27.70 |
