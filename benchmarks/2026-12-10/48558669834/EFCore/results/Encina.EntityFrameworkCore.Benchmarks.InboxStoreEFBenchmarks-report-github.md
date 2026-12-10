```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.1 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   275.9 μs | 441.4 μs | 24.19 μs |  0.92 |    0.09 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 4,237.3 μs | 533.6 μs | 29.25 μs | 14.16 |    0.82 | 2184.16 KB |       68.93 |
| AddAsync                |   164.8 μs | 631.8 μs | 34.63 μs |  0.55 |    0.11 |   23.42 KB |        0.74 |
| GetMessageAsync         |   300.0 μs | 350.0 μs | 19.19 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
