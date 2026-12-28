```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.99 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   286.5 μs | 271.6 μs | 14.89 μs |  1.09 |    0.06 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 3,214.5 μs | 275.8 μs | 15.12 μs | 12.27 |    0.32 | 2184.04 KB |       68.92 |
| AddAsync                |   179.8 μs | 278.0 μs | 15.24 μs |  0.69 |    0.05 |   23.42 KB |        0.74 |
| GetMessageAsync         |   262.2 μs | 144.0 μs |  7.89 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
