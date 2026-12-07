```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.39GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.57 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   197.0 μs |   378.5 μs | 20.74 μs |  0.81 |    0.17 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 2,442.0 μs | 1,090.1 μs | 59.75 μs | 10.02 |    1.91 | 2190.35 KB |       68.62 |
| AddAsync                |   108.7 μs |   266.1 μs | 14.59 μs |  0.45 |    0.10 |   23.48 KB |        0.74 |
| GetMessageAsync         |   251.3 μs |   959.1 μs | 52.57 μs |  1.00 |    0.00 |   31.92 KB |        1.00 |
