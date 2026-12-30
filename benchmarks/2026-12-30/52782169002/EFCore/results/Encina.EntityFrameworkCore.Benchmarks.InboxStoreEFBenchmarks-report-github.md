```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.29 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   212.2 μs | 259.15 μs | 14.21 μs |  1.11 |    0.08 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 4,218.6 μs | 856.61 μs | 46.95 μs | 22.13 |    0.97 | 2184.34 KB |       68.93 |
| AddAsync                |   119.2 μs |  94.60 μs |  5.19 μs |  0.63 |    0.04 |   23.42 KB |        0.74 |
| GetMessageAsync         |   191.0 μs | 168.43 μs |  9.23 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
