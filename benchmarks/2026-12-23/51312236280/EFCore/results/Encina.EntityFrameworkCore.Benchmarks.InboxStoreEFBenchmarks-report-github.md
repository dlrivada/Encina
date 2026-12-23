```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.61 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   226.2 μs | 300.55 μs | 16.47 μs |  1.13 |    0.09 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 4,220.1 μs | 432.00 μs | 23.68 μs | 21.04 |    1.12 | 2184.35 KB |       68.93 |
| AddAsync                |   120.9 μs |  57.91 μs |  3.17 μs |  0.60 |    0.03 |   23.42 KB |        0.74 |
| GetMessageAsync         |   201.1 μs | 217.19 μs | 11.91 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
