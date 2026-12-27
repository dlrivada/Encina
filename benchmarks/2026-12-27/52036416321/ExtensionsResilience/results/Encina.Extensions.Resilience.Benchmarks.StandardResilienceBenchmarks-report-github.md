```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                        | Mean         | Error      | StdDev     | Ratio    | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|---------------------------------------------- |-------------:|-----------:|-----------:|---------:|--------:|-----:|-------:|----------:|------------:|
| NoResilience_Baseline                         |     1.325 μs |  0.0138 μs |  0.0202 μs |     1.00 |    0.00 |    1 | 0.0191 |    1.7 KB |        1.00 |
| StandardResilience_Success                    |     3.119 μs |  0.0237 μs |  0.0339 μs |     2.35 |    0.04 |    2 | 0.0229 |      2 KB |        1.18 |
| StandardResilience_MultipleSequentialRequests |    30.265 μs |  0.1079 μs |  0.1614 μs |    22.85 |    0.36 |    3 | 0.1831 |  19.21 KB |       11.33 |
| StandardResilience_ConcurrentRequests         |    31.734 μs |  0.2273 μs |  0.3402 μs |    23.96 |    0.44 |    4 | 0.2441 |  20.66 KB |       12.19 |
| StandardResilience_WithRetry                  | 1,782.072 μs | 50.6466 μs | 75.8055 μs | 1,345.36 |   59.75 |    5 |      - |  46.51 KB |       27.43 |
