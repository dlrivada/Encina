```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.11 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    77.63 μs | 149.81 μs |  8.211 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   480.47 μs | 146.86 μs |  8.050 μs |  6.23 |    0.56 |  145.01 KB |       51.13 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 2,893.87 μs | 242.89 μs | 13.313 μs | 37.55 |    3.35 | 1329.21 KB |      468.70 |
| MarkAsProcessedAsync                |   207.31 μs | 177.00 μs |  9.702 μs |  2.69 |    0.26 |   11.95 KB |        4.21 |
