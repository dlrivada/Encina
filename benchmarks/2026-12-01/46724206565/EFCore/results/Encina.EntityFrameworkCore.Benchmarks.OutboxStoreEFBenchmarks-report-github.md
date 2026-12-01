```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.42 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    70.99 μs |  32.64 μs |  1.789 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   451.57 μs | 253.92 μs | 13.918 μs |  6.36 |    0.22 |  145.01 KB |       51.13 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 2,666.63 μs | 232.29 μs | 12.732 μs | 37.58 |    0.83 | 1329.37 KB |      468.76 |
| MarkAsProcessedAsync                |   184.02 μs | 290.98 μs | 15.950 μs |  2.59 |    0.20 |   11.84 KB |        4.17 |
