```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.24 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   179.6 μs | 282.7 μs | 15.50 μs |  1.05 |    0.12 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 2,334.8 μs | 725.1 μs | 39.75 μs | 13.71 |    1.25 | 2184.04 KB |       68.92 |
| AddAsync                |   101.8 μs | 160.3 μs |  8.79 μs |  0.60 |    0.07 |   23.42 KB |        0.74 |
| GetMessageAsync         |   171.5 μs | 309.4 μs | 16.96 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
