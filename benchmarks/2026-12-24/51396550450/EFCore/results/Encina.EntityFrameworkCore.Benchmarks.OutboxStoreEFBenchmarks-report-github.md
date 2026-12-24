```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    32.93 μs | 103.65 μs |  5.681 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   342.11 μs | 291.66 μs | 15.987 μs | 10.61 |    1.74 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 2,358.31 μs | 748.53 μs | 41.029 μs | 73.16 |   11.70 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   121.35 μs | 269.88 μs | 14.793 μs |  3.76 |    0.72 |   11.71 KB |        4.22 |
