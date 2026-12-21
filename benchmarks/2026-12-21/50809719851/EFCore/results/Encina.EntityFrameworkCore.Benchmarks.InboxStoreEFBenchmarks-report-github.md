```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   290.0 μs | 571.23 μs | 31.31 μs |  1.15 |    0.11 |    34.2 KB |        1.08 |
| GetExpiredMessagesAsync | 8,818.5 μs | 729.45 μs | 39.98 μs | 35.04 |    0.47 | 2184.04 KB |       68.92 |
| AddAsync                |   155.8 μs | 239.72 μs | 13.14 μs |  0.62 |    0.05 |   23.42 KB |        0.74 |
| GetMessageAsync         |   251.7 μs |  69.26 μs |  3.80 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
