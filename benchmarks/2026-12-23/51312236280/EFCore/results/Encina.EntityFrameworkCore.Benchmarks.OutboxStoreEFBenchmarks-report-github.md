```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.99 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    87.43 μs | 115.06 μs |  6.307 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   705.26 μs | 841.23 μs | 46.111 μs |  8.10 |    0.69 |  141.97 KB |       51.19 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,113.74 μs | 646.14 μs | 35.417 μs | 47.22 |    3.06 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   253.33 μs | 454.53 μs | 24.915 μs |  2.91 |    0.31 |   11.71 KB |        4.22 |
