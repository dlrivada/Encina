```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   240.8 μs | 581.07 μs | 31.85 μs |  1.26 |    0.15 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 4,215.2 μs | 373.46 μs | 20.47 μs | 22.08 |    0.31 | 2184.04 KB |       68.92 |
| AddAsync                |   145.9 μs | 490.25 μs | 26.87 μs |  0.76 |    0.12 |   23.42 KB |        0.74 |
| GetMessageAsync         |   190.9 μs |  54.49 μs |  2.99 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
