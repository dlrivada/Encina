```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.29 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   285.5 μs | 245.3 μs | 13.45 μs |  1.01 |    0.05 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 3,251.1 μs | 423.8 μs | 23.23 μs | 11.52 |    0.22 | 2184.04 KB |       68.67 |
| AddAsync                |   185.4 μs | 209.6 μs | 11.49 μs |  0.66 |    0.04 |   23.42 KB |        0.74 |
| GetMessageAsync         |   282.3 μs | 107.9 μs |  5.91 μs |  1.00 |    0.00 |    31.8 KB |        1.00 |
