```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.63 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   268.1 μs | 301.49 μs | 16.53 μs |  1.20 |    0.07 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 8,591.4 μs | 151.58 μs |  8.31 μs | 38.47 |    1.08 | 2190.35 KB |       68.85 |
| AddAsync                |   139.6 μs |  66.23 μs |  3.63 μs |  0.63 |    0.02 |   23.48 KB |        0.74 |
| GetMessageAsync         |   223.5 μs | 132.67 μs |  7.27 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
