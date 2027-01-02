```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.96 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev  | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|--------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   289.0 μs |  91.29 μs | 5.00 μs |  1.16 |    0.02 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 3,261.4 μs | 159.93 μs | 8.77 μs | 13.14 |    0.15 | 2184.04 KB |       68.92 |
| AddAsync                |   164.4 μs |  51.66 μs | 2.83 μs |  0.66 |    0.01 |   23.42 KB |        0.74 |
| GetMessageAsync         |   248.3 μs |  60.44 μs | 3.31 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
