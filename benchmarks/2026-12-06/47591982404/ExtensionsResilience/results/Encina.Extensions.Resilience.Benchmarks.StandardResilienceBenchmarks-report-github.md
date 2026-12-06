```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.90GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.05 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                        | Mean         | Error      | StdDev     | Median       | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|-----------:|-----------:|-------------:|-------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.871 μs |  0.0074 μs |  0.0111 μs |     1.870 μs |   1.00 |    0.00 |    1 | 0.0210 |   1.82 KB |        1.00 |
| StandardResilience_Success                    |     4.313 μs |  0.0158 μs |  0.0227 μs |     4.318 μs |   2.31 |    0.02 |    2 | 0.0229 |   2.13 KB |        1.17 |
| StandardResilience_MultipleSequentialRequests |    42.743 μs |  0.5875 μs |  0.7843 μs |    42.240 μs |  22.85 |    0.43 |    3 | 0.2441 |  20.15 KB |       11.07 |
| StandardResilience_ConcurrentRequests         |    43.923 μs |  0.1127 μs |  0.1505 μs |    43.960 μs |  23.48 |    0.16 |    3 | 0.2441 |   21.6 KB |       11.87 |
| StandardResilience_WithRetry                  | 1,796.680 μs | 27.5827 μs | 39.5582 μs | 1,793.493 μs | 960.46 |   21.52 |    4 |      - |  50.39 KB |       27.68 |
