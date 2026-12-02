```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.48 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   299.8 μs | 108.4 μs |  5.94 μs |  1.31 |    0.05 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 9,022.5 μs | 403.9 μs | 22.14 μs | 39.47 |    1.30 | 2190.35 KB |       68.85 |
| AddAsync                |   147.4 μs | 217.8 μs | 11.94 μs |  0.64 |    0.05 |   23.48 KB |        0.74 |
| GetMessageAsync         |   228.8 μs | 155.6 μs |  8.53 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
