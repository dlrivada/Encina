```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.78GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.04 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     2.429 μs |   0.2199 μs |  0.0121 μs |   1.00 |    0.00 |    1 | 0.1106 |   1.82 KB |        1.00 |
| StandardResilience_Success                    |     5.905 μs |   0.1677 μs |  0.0092 μs |   2.43 |    0.01 |    2 | 0.1297 |   2.13 KB |        1.17 |
| StandardResilience_MultipleSequentialRequests |    57.884 μs |   3.5295 μs |  0.1935 μs |  23.83 |    0.12 |    3 | 1.2207 |  20.15 KB |       11.07 |
| StandardResilience_ConcurrentRequests         |    60.950 μs |   3.9328 μs |  0.2156 μs |  25.09 |    0.13 |    3 | 1.2207 |   21.6 KB |       11.87 |
| StandardResilience_WithRetry                  | 1,843.121 μs | 381.0798 μs | 20.8883 μs | 758.68 |    8.13 |    4 | 1.9531 |  50.46 KB |       27.72 |
