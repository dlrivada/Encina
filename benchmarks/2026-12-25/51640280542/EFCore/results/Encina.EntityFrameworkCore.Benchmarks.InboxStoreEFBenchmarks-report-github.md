```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.27 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean        | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |------------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   179.37 μs | 484.02 μs | 26.53 μs |  1.08 |    0.17 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 2,295.39 μs | 686.29 μs | 37.62 μs | 13.81 |    1.19 | 2184.35 KB |       68.93 |
| AddAsync                |    99.48 μs | 263.72 μs | 14.46 μs |  0.60 |    0.09 |   23.42 KB |        0.74 |
| GetMessageAsync         |   167.25 μs | 302.59 μs | 16.59 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
