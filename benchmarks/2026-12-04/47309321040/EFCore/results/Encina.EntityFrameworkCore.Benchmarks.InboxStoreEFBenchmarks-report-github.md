```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.34GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.43 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   176.7 μs | 346.8 μs | 19.01 μs |  0.89 |    0.18 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 2,578.3 μs | 572.5 μs | 31.38 μs | 12.92 |    2.35 | 2190.35 KB |       68.85 |
| AddAsync                |   133.5 μs | 385.6 μs | 21.14 μs |  0.67 |    0.15 |   23.48 KB |        0.74 |
| GetMessageAsync         |   205.3 μs | 756.8 μs | 41.48 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
