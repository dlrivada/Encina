```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.94 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   311.7 μs | 226.5 μs | 12.41 μs |  1.17 |    0.07 |    34.2 KB |        1.08 |
| GetExpiredMessagesAsync | 3,220.1 μs | 836.6 μs | 45.86 μs | 12.09 |    0.56 | 2184.15 KB |       68.93 |
| AddAsync                |   174.7 μs | 353.4 μs | 19.37 μs |  0.66 |    0.07 |   23.42 KB |        0.74 |
| GetMessageAsync         |   266.9 μs | 258.1 μs | 14.15 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
