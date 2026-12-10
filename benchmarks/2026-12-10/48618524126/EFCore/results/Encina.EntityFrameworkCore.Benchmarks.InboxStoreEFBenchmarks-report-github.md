```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error       | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|------------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   348.5 μs |   349.90 μs | 19.18 μs |  1.02 |    0.06 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 3,353.2 μs | 1,316.83 μs | 72.18 μs |  9.82 |    0.38 | 2184.04 KB |       68.92 |
| AddAsync                |   188.3 μs |    53.11 μs |  2.91 μs |  0.55 |    0.02 |   23.42 KB |        0.74 |
| GetMessageAsync         |   341.8 μs |   244.36 μs | 13.39 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
