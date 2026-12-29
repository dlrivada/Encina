```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.92 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   270.0 μs |  67.35 μs |  3.69 μs |  1.01 |    0.05 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 3,232.3 μs | 528.83 μs | 28.99 μs | 12.14 |    0.53 | 2184.12 KB |       68.93 |
| AddAsync                |   189.6 μs | 181.21 μs |  9.93 μs |  0.71 |    0.04 |   23.42 KB |        0.74 |
| GetMessageAsync         |   266.8 μs | 243.39 μs | 13.34 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
