```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.49 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   206.7 μs |  94.81 μs |  5.20 μs |  1.07 |    0.07 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 4,195.4 μs | 643.66 μs | 35.28 μs | 21.64 |    1.44 | 2190.35 KB |       68.85 |
| AddAsync                |   113.6 μs |  59.02 μs |  3.24 μs |  0.59 |    0.04 |   23.48 KB |        0.74 |
| GetMessageAsync         |   194.6 μs | 280.67 μs | 15.38 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
