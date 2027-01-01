```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   284.3 μs |  62.17 μs |  3.41 μs |  1.13 |    0.06 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 3,606.2 μs | 816.51 μs | 44.76 μs | 14.35 |    0.79 | 2184.04 KB |       68.92 |
| AddAsync                |   167.2 μs | 314.84 μs | 17.26 μs |  0.67 |    0.07 |   23.42 KB |        0.74 |
| GetMessageAsync         |   251.9 μs | 291.30 μs | 15.97 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
