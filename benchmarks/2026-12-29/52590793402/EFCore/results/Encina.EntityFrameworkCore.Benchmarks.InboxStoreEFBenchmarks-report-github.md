```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.66 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   268.1 μs | 415.89 μs | 22.80 μs |  1.21 |    0.09 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 8,378.6 μs | 642.99 μs | 35.24 μs | 37.71 |    0.74 | 2184.04 KB |       68.92 |
| AddAsync                |   137.3 μs |  51.84 μs |  2.84 μs |  0.62 |    0.02 |   23.42 KB |        0.74 |
| GetMessageAsync         |   222.3 μs |  89.47 μs |  4.90 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
