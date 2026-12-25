```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    34.93 μs | 103.02 μs |  5.647 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   353.26 μs | 220.52 μs | 12.087 μs | 10.29 |    1.45 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 2,373.28 μs | 307.15 μs | 16.836 μs | 69.13 |    9.54 | 1297.94 KB |      467.99 |
| MarkAsProcessedAsync                |   111.62 μs | 348.83 μs | 19.121 μs |  3.25 |    0.66 |   11.71 KB |        4.22 |
