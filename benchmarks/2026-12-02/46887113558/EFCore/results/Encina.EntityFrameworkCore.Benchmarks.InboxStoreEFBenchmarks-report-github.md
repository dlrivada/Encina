```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.14 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   290.6 μs |   305.2 μs | 16.73 μs |  0.97 |    0.10 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 3,236.4 μs | 1,134.4 μs | 62.18 μs | 10.82 |    0.96 | 2190.46 KB |       68.60 |
| AddAsync                |   168.6 μs |   132.7 μs |  7.27 μs |  0.56 |    0.05 |   23.48 KB |        0.74 |
| GetMessageAsync         |   301.1 μs |   523.7 μs | 28.71 μs |  1.00 |    0.00 |   31.93 KB |        1.00 |
