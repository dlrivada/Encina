```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.03 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     2.480 μs |   0.0445 μs |  0.0024 μs |   1.00 |    0.00 |    1 | 0.1106 |   1.82 KB |        1.00 |
| StandardResilience_Success                    |     5.934 μs |   0.0605 μs |  0.0033 μs |   2.39 |    0.00 |    2 | 0.1297 |   2.13 KB |        1.17 |
| StandardResilience_MultipleSequentialRequests |    60.087 μs |   3.2939 μs |  0.1805 μs |  24.23 |    0.07 |    3 | 1.2207 |  20.15 KB |       11.07 |
| StandardResilience_ConcurrentRequests         |    64.174 μs |   4.0000 μs |  0.2193 μs |  25.88 |    0.08 |    3 | 1.2207 |   21.6 KB |       11.87 |
| StandardResilience_WithRetry                  | 1,956.181 μs | 367.8439 μs | 20.1628 μs | 788.76 |    7.07 |    4 | 3.9063 |  72.21 KB |       39.67 |
