```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.78GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error       | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|------------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   300.5 μs |   657.46 μs | 36.04 μs |  1.15 |    0.12 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 7,308.3 μs | 1,382.10 μs | 75.76 μs | 28.01 |    0.42 | 2184.27 KB |       68.93 |
| AddAsync                |   206.4 μs |   297.41 μs | 16.30 μs |  0.79 |    0.05 |   23.42 KB |        0.74 |
| GetMessageAsync         |   261.0 μs |    64.48 μs |  3.53 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
