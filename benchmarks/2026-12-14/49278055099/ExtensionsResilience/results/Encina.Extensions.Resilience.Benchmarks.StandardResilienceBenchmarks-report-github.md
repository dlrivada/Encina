```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.6 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     2.329 μs |   0.1195 μs |  0.0066 μs |   1.00 |    0.00 |    1 | 0.1030 |    1.7 KB |        1.00 |
| StandardResilience_Success                    |     5.691 μs |   0.4235 μs |  0.0232 μs |   2.44 |    0.01 |    2 | 0.1221 |      2 KB |        1.18 |
| StandardResilience_ConcurrentRequests         |    60.092 μs |   0.9994 μs |  0.0548 μs |  25.80 |    0.07 |    3 | 1.2207 |  20.66 KB |       12.19 |
| StandardResilience_MultipleSequentialRequests |    60.231 μs |   4.0108 μs |  0.2198 μs |  25.86 |    0.10 |    3 | 1.1597 |  19.21 KB |       11.33 |
| StandardResilience_WithRetry                  | 1,893.112 μs | 837.9336 μs | 45.9300 μs | 812.93 |   17.19 |    4 | 3.9063 |  70.47 KB |       41.57 |
