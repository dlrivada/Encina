```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.18 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   337.4 μs | 351.3 μs | 19.26 μs |  1.06 |    0.11 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 3,278.6 μs | 918.8 μs | 50.36 μs | 10.34 |    0.99 | 2190.35 KB |       68.85 |
| AddAsync                |   206.2 μs | 312.8 μs | 17.15 μs |  0.65 |    0.08 |   23.48 KB |        0.74 |
| GetMessageAsync         |   319.6 μs | 604.6 μs | 33.14 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
