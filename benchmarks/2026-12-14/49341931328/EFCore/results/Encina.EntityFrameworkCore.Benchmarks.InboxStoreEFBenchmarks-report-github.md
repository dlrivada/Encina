```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   219.5 μs | 510.65 μs | 27.99 μs |  1.19 |    0.14 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 4,202.4 μs | 883.80 μs | 48.44 μs | 22.71 |    1.07 | 2184.04 KB |       68.92 |
| AddAsync                |   117.6 μs |  82.05 μs |  4.50 μs |  0.64 |    0.04 |   23.42 KB |        0.74 |
| GetMessageAsync         |   185.4 μs | 177.45 μs |  9.73 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
