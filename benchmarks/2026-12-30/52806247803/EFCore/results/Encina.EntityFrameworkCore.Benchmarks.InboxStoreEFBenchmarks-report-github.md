```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   283.1 μs | 265.7 μs | 14.56 μs |  1.11 |    0.06 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 3,218.7 μs | 326.4 μs | 17.89 μs | 12.60 |    0.44 | 2184.04 KB |       68.92 |
| AddAsync                |   167.3 μs | 254.3 μs | 13.94 μs |  0.66 |    0.05 |   23.42 KB |        0.74 |
| GetMessageAsync         |   255.7 μs | 189.7 μs | 10.40 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
