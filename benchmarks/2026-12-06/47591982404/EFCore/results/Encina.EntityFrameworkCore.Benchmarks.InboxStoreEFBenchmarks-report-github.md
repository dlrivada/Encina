```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.45 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   212.7 μs |  9.48 μs | 13.89 μs |  1.16 |    0.08 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 4,193.8 μs | 47.92 μs | 67.17 μs | 22.86 |    0.88 | 2190.35 KB |       68.85 |
| AddAsync                |   118.2 μs |  5.73 μs |  8.03 μs |  0.64 |    0.05 |   23.48 KB |        0.74 |
| GetMessageAsync         |   183.7 μs |  4.94 μs |  6.77 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
