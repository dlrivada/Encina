```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.31 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   298.3 μs |  99.35 μs |  5.45 μs |  1.11 |    0.04 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 3,248.8 μs | 907.58 μs | 49.75 μs | 12.07 |    0.42 | 2184.35 KB |       68.93 |
| AddAsync                |   178.1 μs | 290.45 μs | 15.92 μs |  0.66 |    0.06 |   23.42 KB |        0.74 |
| GetMessageAsync         |   269.5 μs | 188.06 μs | 10.31 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
