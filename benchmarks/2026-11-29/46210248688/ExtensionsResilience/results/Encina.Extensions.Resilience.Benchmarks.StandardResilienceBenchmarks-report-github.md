```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.38GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                        | Mean         | Error      | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|-----------:|-----------:|-------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.857 μs |  0.0330 μs |  0.0484 μs |   1.00 |    0.04 |    1 | 0.1106 |   1.83 KB |        1.00 |
| StandardResilience_Success                    |     3.644 μs |  0.0189 μs |  0.0253 μs |   1.96 |    0.05 |    2 | 0.1297 |   2.15 KB |        1.18 |
| StandardResilience_MultipleSequentialRequests |    37.484 μs |  0.7226 μs |  1.0591 μs |  20.20 |    0.76 |    3 | 1.2207 |  20.38 KB |       11.15 |
| StandardResilience_ConcurrentRequests         |    38.957 μs |  0.6322 μs |  0.9266 μs |  20.99 |    0.72 |    3 | 1.2817 |  21.84 KB |       11.95 |
| StandardResilience_WithRetry                  | 1,698.392 μs | 22.2029 μs | 31.8427 μs | 915.03 |   28.58 |    4 | 1.9531 |   52.6 KB |       28.77 |
