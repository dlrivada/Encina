```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error       | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|------------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   325.1 μs |   146.25 μs |  8.02 μs |  1.13 |    0.09 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 9,204.2 μs | 1,301.60 μs | 71.35 μs | 32.01 |    2.40 | 2190.35 KB |       68.85 |
| AddAsync                |   194.0 μs |    20.84 μs |  1.14 μs |  0.67 |    0.05 |   23.48 KB |        0.74 |
| GetMessageAsync         |   288.9 μs |   456.01 μs | 25.00 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
