```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.57 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.707 μs |   0.6018 μs |  0.0330 μs |     1.00 |    0.00 |    1 | 0.1106 |   1.82 KB |        1.00 |
| StandardResilience_Success                    |     4.247 μs |   0.2711 μs |  0.0149 μs |     2.49 |    0.04 |    2 | 0.1297 |   2.13 KB |        1.17 |
| StandardResilience_MultipleSequentialRequests |    42.346 μs |   2.7153 μs |  0.1488 μs |    24.82 |    0.42 |    3 | 1.2207 |  20.15 KB |       11.07 |
| StandardResilience_ConcurrentRequests         |    43.722 μs |   3.5872 μs |  0.1966 μs |    25.62 |    0.44 |    3 | 1.2817 |   21.6 KB |       11.87 |
| StandardResilience_WithRetry                  | 1,836.589 μs | 422.3926 μs | 23.1528 μs | 1,076.32 |   21.34 |    4 | 3.9063 |  72.15 KB |       39.64 |
