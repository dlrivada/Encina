```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error        | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-------------:|----------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   285.4 μs |    330.07 μs |  18.09 μs |  0.85 |    0.07 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 9,789.6 μs | 12,648.81 μs | 693.32 μs | 29.28 |    2.60 | 2184.04 KB |       68.92 |
| AddAsync                |   185.7 μs |     81.22 μs |   4.45 μs |  0.56 |    0.04 |   23.42 KB |        0.74 |
| GetMessageAsync         |   335.6 μs |    465.14 μs |  25.50 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
