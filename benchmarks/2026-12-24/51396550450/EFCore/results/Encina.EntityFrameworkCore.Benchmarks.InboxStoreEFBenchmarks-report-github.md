```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.34 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error       | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|------------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   273.0 μs |    97.82 μs |  5.36 μs |  0.97 |    0.05 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 3,307.7 μs | 1,762.70 μs | 96.62 μs | 11.76 |    0.67 | 2184.04 KB |       68.92 |
| AddAsync                |   177.2 μs |   277.22 μs | 15.20 μs |  0.63 |    0.06 |   23.42 KB |        0.74 |
| GetMessageAsync         |   282.0 μs |   310.36 μs | 17.01 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
