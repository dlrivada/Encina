```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.56 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|----------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   278.6 μs |   267.7 μs |  14.67 μs |  1.12 |    0.11 |   34.19 KB |        1.07 |
| GetExpiredMessagesAsync | 9,216.9 μs | 3,824.0 μs | 209.61 μs | 36.94 |    3.48 | 2197.47 KB |       68.79 |
| AddAsync                |   157.4 μs |   384.1 μs |  21.05 μs |  0.63 |    0.09 |   23.56 KB |        0.74 |
| GetMessageAsync         |   251.4 μs |   483.3 μs |  26.49 μs |  1.00 |    0.00 |   31.95 KB |        1.00 |
