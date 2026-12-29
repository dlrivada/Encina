```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.54GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.16 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   276.5 μs |  97.41 μs |  5.34 μs |  1.07 |    0.05 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 3,536.6 μs | 407.95 μs | 22.36 μs | 13.68 |    0.59 | 2184.04 KB |       68.92 |
| AddAsync                |   172.3 μs | 193.53 μs | 10.61 μs |  0.67 |    0.05 |   23.42 KB |        0.74 |
| GetMessageAsync         |   259.0 μs | 238.03 μs | 13.05 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
