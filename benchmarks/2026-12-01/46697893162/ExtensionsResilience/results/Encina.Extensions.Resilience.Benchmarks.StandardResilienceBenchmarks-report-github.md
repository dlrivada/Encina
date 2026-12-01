```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.97 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error         | StdDev      | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|--------------:|------------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.700 μs |     0.2285 μs |   0.0125 μs |     1.00 |    0.00 |    1 | 0.1106 |   1.82 KB |        1.00 |
| StandardResilience_Success                    |     4.236 μs |     0.4393 μs |   0.0241 μs |     2.49 |    0.02 |    2 | 0.1297 |   2.13 KB |        1.17 |
| StandardResilience_MultipleSequentialRequests |    41.867 μs |     3.8739 μs |   0.2123 μs |    24.63 |    0.19 |    3 | 1.2207 |  20.15 KB |       11.07 |
| StandardResilience_ConcurrentRequests         |    43.682 μs |     4.2204 μs |   0.2313 μs |    25.69 |    0.20 |    3 | 1.2817 |   21.6 KB |       11.87 |
| StandardResilience_WithRetry                  | 1,819.469 μs | 2,135.5769 μs | 117.0582 μs | 1,070.27 |   60.02 |    4 | 3.9063 |  72.69 KB |       39.93 |
