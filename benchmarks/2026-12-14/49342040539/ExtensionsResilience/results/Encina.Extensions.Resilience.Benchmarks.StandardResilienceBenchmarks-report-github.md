```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.84 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.497 μs |   0.0977 μs |  0.0054 μs |     1.00 |    0.00 |    1 | 0.1030 |    1.7 KB |        1.00 |
| StandardResilience_Success                    |     4.094 μs |   2.1299 μs |  0.1167 μs |     2.73 |    0.07 |    2 | 0.1221 |      2 KB |        1.18 |
| StandardResilience_MultipleSequentialRequests |    39.823 μs |   1.4132 μs |  0.0775 μs |    26.59 |    0.09 |    3 | 1.1597 |  19.21 KB |       11.33 |
| StandardResilience_ConcurrentRequests         |    41.875 μs |   0.6474 μs |  0.0355 μs |    27.96 |    0.09 |    3 | 1.2207 |  20.66 KB |       12.19 |
| StandardResilience_WithRetry                  | 1,719.150 μs | 986.0434 μs | 54.0484 μs | 1,148.06 |   31.46 |    4 | 1.9531 |  46.42 KB |       27.38 |
