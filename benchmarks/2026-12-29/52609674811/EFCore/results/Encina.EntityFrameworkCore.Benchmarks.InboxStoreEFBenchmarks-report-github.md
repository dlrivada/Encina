```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   317.4 μs | 146.01 μs |  8.00 μs |  1.08 |    0.06 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 3,373.1 μs | 505.91 μs | 27.73 μs | 11.46 |    0.56 | 2184.35 KB |       68.93 |
| AddAsync                |   180.3 μs |  52.35 μs |  2.87 μs |  0.61 |    0.03 |   23.42 KB |        0.74 |
| GetMessageAsync         |   294.9 μs | 291.05 μs | 15.95 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
