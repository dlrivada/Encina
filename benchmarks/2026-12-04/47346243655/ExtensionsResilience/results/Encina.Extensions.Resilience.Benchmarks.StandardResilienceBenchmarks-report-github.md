```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.63 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.347 μs |   0.1329 μs |  0.0073 μs |     1.00 |    0.00 |    1 | 0.0210 |   1.82 KB |        1.00 |
| StandardResilience_Success                    |     3.164 μs |   0.3945 μs |  0.0216 μs |     2.35 |    0.02 |    2 | 0.0229 |   2.13 KB |        1.17 |
| StandardResilience_ConcurrentRequests         |    32.666 μs |   0.7570 μs |  0.0415 μs |    24.24 |    0.12 |    3 | 0.2441 |   21.6 KB |       11.87 |
| StandardResilience_MultipleSequentialRequests |    32.716 μs |   3.5006 μs |  0.1919 μs |    24.28 |    0.17 |    3 | 0.2441 |  20.15 KB |       11.07 |
| StandardResilience_WithRetry                  | 1,842.964 μs | 556.8057 μs | 30.5204 μs | 1,367.85 |   20.63 |    4 |      - |  72.89 KB |       40.04 |
