```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.39GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.65 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   328.1 μs | 1,463.5 μs | 80.22 μs |  0.99 |    0.23 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 2,892.7 μs |   509.8 μs | 27.95 μs |  8.75 |    0.86 | 2190.35 KB |       68.85 |
| AddAsync                |   190.6 μs |   610.4 μs | 33.46 μs |  0.58 |    0.10 |   23.48 KB |        0.74 |
| GetMessageAsync         |   333.6 μs |   726.3 μs | 39.81 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
