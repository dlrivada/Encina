```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.97 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.660 μs |   0.1427 μs |  0.0078 μs |     1.00 |    0.00 |    1 | 0.1106 |   1.82 KB |        1.00 |
| StandardResilience_Success                    |     4.247 μs |   0.1932 μs |  0.0106 μs |     2.56 |    0.01 |    2 | 0.1297 |   2.13 KB |        1.17 |
| StandardResilience_MultipleSequentialRequests |    42.331 μs |   0.9338 μs |  0.0512 μs |    25.50 |    0.11 |    3 | 1.2207 |  20.15 KB |       11.07 |
| StandardResilience_ConcurrentRequests         |    43.395 μs |   1.0658 μs |  0.0584 μs |    26.14 |    0.11 |    3 | 1.2817 |   21.6 KB |       11.87 |
| StandardResilience_WithRetry                  | 1,734.151 μs | 608.7756 μs | 33.3690 μs | 1,044.56 |   17.92 |    4 | 1.9531 |   50.5 KB |       27.74 |
