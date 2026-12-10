```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.56 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.621 μs |   0.4736 μs |  0.0260 μs |     1.00 |    0.00 |    1 | 0.1030 |    1.7 KB |        1.00 |
| StandardResilience_Success                    |     4.118 μs |   0.3935 μs |  0.0216 μs |     2.54 |    0.04 |    2 | 0.1221 |      2 KB |        1.18 |
| StandardResilience_MultipleSequentialRequests |    42.599 μs |  35.8301 μs |  1.9640 μs |    26.29 |    1.11 |    3 | 1.1597 |  19.21 KB |       11.33 |
| StandardResilience_ConcurrentRequests         |    43.102 μs |  19.3697 μs |  1.0617 μs |    26.60 |    0.68 |    3 | 1.2207 |  20.66 KB |       12.19 |
| StandardResilience_WithRetry                  | 1,799.650 μs | 411.7929 μs | 22.5718 μs | 1,110.58 |   19.67 |    4 | 3.9063 |  70.23 KB |       41.42 |
