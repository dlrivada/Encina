```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.85GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.16 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     2.195 μs |   0.1076 μs |  0.0059 μs |   1.00 |    0.00 |    1 | 0.1030 |    1.7 KB |        1.00 |
| StandardResilience_Success                    |     5.719 μs |   0.5663 μs |  0.0310 μs |   2.61 |    0.01 |    2 | 0.1221 |      2 KB |        1.18 |
| StandardResilience_MultipleSequentialRequests |    55.883 μs |   2.6888 μs |  0.1474 μs |  25.46 |    0.08 |    3 | 1.1597 |  19.21 KB |       11.33 |
| StandardResilience_ConcurrentRequests         |    61.206 μs |   1.3010 μs |  0.0713 μs |  27.89 |    0.07 |    3 | 1.2207 |  20.66 KB |       12.19 |
| StandardResilience_WithRetry                  | 1,824.123 μs | 866.5780 μs | 47.5001 μs | 831.20 |   18.84 |    4 | 1.9531 |  46.41 KB |       27.38 |
