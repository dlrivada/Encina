```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.92 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    73.98 μs |  62.41 μs |  3.421 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   520.39 μs | 238.53 μs | 13.075 μs |  7.04 |    0.32 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,064.45 μs | 165.13 μs |  9.051 μs | 41.48 |    1.66 | 1298.25 KB |      468.10 |
| MarkAsProcessedAsync                |   209.49 μs | 427.29 μs | 23.421 μs |  2.84 |    0.30 |   11.71 KB |        4.22 |
