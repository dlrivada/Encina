```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.36 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|----------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   292.7 μs |   290.4 μs |  15.92 μs |  0.97 |    0.05 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 3,526.0 μs | 4,738.0 μs | 259.71 μs | 11.72 |    0.80 | 2184.34 KB |       68.93 |
| AddAsync                |   189.4 μs |   155.7 μs |   8.53 μs |  0.63 |    0.03 |   23.42 KB |        0.74 |
| GetMessageAsync         |   301.0 μs |   157.0 μs |   8.61 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
