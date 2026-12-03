```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.47 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   344.1 μs |   346.9 μs | 19.02 μs |  1.23 |    0.15 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 4,447.0 μs | 1,629.1 μs | 89.30 μs | 15.91 |    1.82 | 2190.35 KB |       68.85 |
| AddAsync                |   187.4 μs |   647.3 μs | 35.48 μs |  0.67 |    0.13 |   23.48 KB |        0.74 |
| GetMessageAsync         |   282.9 μs |   715.9 μs | 39.24 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
