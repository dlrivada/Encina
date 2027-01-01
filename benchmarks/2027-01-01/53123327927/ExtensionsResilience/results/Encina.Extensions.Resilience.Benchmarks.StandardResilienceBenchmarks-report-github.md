```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.07GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.769 μs |   0.1375 μs |  0.0075 μs |     1.00 |    0.00 |    1 | 0.0191 |    1.7 KB |        1.00 |
| StandardResilience_Success                    |     3.970 μs |   0.8912 μs |  0.0489 μs |     2.24 |    0.03 |    2 | 0.0229 |      2 KB |        1.18 |
| StandardResilience_MultipleSequentialRequests |    39.124 μs |   1.8412 μs |  0.1009 μs |    22.11 |    0.10 |    3 | 0.1831 |  19.21 KB |       11.33 |
| StandardResilience_ConcurrentRequests         |    40.192 μs |   1.6921 μs |  0.0927 μs |    22.71 |    0.10 |    3 | 0.2441 |  20.66 KB |       12.19 |
| StandardResilience_WithRetry                  | 1,809.715 μs | 684.1880 μs | 37.5027 μs | 1,022.76 |   18.74 |    4 |      - |  70.67 KB |       41.69 |
