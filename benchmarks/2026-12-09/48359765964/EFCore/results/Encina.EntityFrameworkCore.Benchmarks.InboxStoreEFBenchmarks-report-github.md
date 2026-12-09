```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error       | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|------------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   303.9 μs |   378.81 μs | 20.76 μs |  1.01 |    0.10 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 3,407.7 μs | 1,188.37 μs | 65.14 μs | 11.27 |    0.97 | 2184.35 KB |       68.93 |
| AddAsync                |   182.9 μs |    42.17 μs |  2.31 μs |  0.61 |    0.05 |   23.42 KB |        0.74 |
| GetMessageAsync         |   304.1 μs |   522.37 μs | 28.63 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
