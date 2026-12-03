```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.48 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error       | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|------------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   220.2 μs |   162.13 μs |  8.89 μs |  1.13 |    0.05 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 4,215.6 μs | 1,054.55 μs | 57.80 μs | 21.59 |    0.57 | 2190.35 KB |       68.85 |
| AddAsync                |   115.3 μs |    41.60 μs |  2.28 μs |  0.59 |    0.02 |   23.48 KB |        0.74 |
| GetMessageAsync         |   195.4 μs |    95.87 μs |  5.25 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
