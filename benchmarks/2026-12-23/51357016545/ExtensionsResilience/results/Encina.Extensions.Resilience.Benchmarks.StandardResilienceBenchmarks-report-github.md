```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.05GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.12 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                        | Mean         | Error       | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|------------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.718 μs |   0.1272 μs |  0.0070 μs |     1.00 |    0.00 |    1 | 0.0191 |    1.7 KB |        1.00 |
| StandardResilience_Success                    |     3.992 μs |   0.2137 μs |  0.0117 μs |     2.32 |    0.01 |    2 | 0.0229 |      2 KB |        1.18 |
| StandardResilience_MultipleSequentialRequests |    39.100 μs |   2.4341 μs |  0.1334 μs |    22.76 |    0.10 |    3 | 0.1831 |  19.21 KB |       11.33 |
| StandardResilience_ConcurrentRequests         |    41.662 μs |   1.0001 μs |  0.0548 μs |    24.25 |    0.09 |    3 | 0.2441 |  20.66 KB |       12.19 |
| StandardResilience_WithRetry                  | 1,754.010 μs | 634.3707 μs | 34.7720 μs | 1,021.10 |   17.89 |    4 |      - |  46.44 KB |       27.39 |
