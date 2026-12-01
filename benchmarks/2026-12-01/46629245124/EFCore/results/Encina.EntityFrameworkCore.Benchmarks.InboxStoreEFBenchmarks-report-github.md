```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.37 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean        | Error       | StdDev     | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |------------:|------------:|-----------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   175.95 μs |   272.26 μs |  14.923 μs |  1.08 |    0.13 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 2,269.20 μs | 2,202.35 μs | 120.718 μs | 13.98 |    1.53 | 2190.66 KB |       68.86 |
| AddAsync                |    95.64 μs |   179.27 μs |   9.827 μs |  0.59 |    0.08 |   23.48 KB |        0.74 |
| GetMessageAsync         |   163.67 μs |   322.78 μs |  17.693 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
