```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.731 μs |   0.0973 μs |  0.0053 μs |     1.00 |    0.00 |    1 | 0.0191 |    1.7 KB |        1.00 |
| StandardResilience_Success                    |     4.056 μs |   0.0585 μs |  0.0032 μs |     2.34 |    0.01 |    2 | 0.0229 |      2 KB |        1.18 |
| StandardResilience_MultipleSequentialRequests |    40.343 μs |   1.7485 μs |  0.0958 μs |    23.30 |    0.08 |    3 | 0.1831 |  19.21 KB |       11.33 |
| StandardResilience_ConcurrentRequests         |    42.604 μs |   1.9417 μs |  0.1064 μs |    24.61 |    0.08 |    3 | 0.2441 |  20.66 KB |       12.19 |
| StandardResilience_WithRetry                  | 1,838.112 μs | 533.5911 μs | 29.2479 μs | 1,061.69 |   14.90 |    4 |      - |  46.45 KB |       27.40 |
