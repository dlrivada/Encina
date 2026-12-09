```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.75 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   332.5 μs | 175.97 μs |  9.65 μs |  0.98 |    0.06 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 3,506.5 μs | 325.80 μs | 17.86 μs | 10.30 |    0.63 | 2184.19 KB |       68.93 |
| AddAsync                |   198.8 μs |  74.59 μs |  4.09 μs |  0.58 |    0.04 |   23.42 KB |        0.74 |
| GetMessageAsync         |   341.6 μs | 433.49 μs | 23.76 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
