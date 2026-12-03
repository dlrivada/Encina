```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error       | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|------------:|----------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   303.7 μs |   183.18 μs |  10.04 μs |  1.13 |    0.04 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 9,322.6 μs | 2,545.14 μs | 139.51 μs | 34.61 |    0.72 | 2190.35 KB |       68.85 |
| AddAsync                |   163.4 μs |   309.82 μs |  16.98 μs |  0.61 |    0.06 |   23.48 KB |        0.74 |
| GetMessageAsync         |   269.5 μs |    93.82 μs |   5.14 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
