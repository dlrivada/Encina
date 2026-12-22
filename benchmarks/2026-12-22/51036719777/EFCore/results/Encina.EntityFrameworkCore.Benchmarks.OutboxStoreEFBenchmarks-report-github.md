```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.05 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    58.27 μs |  73.93 μs |  4.052 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   674.82 μs | 540.95 μs | 29.651 μs | 11.62 |    0.85 |  142.12 KB |       51.24 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,720.35 μs | 781.06 μs | 42.813 μs | 81.27 |    5.10 | 1297.94 KB |      467.99 |
| MarkAsProcessedAsync                |   171.34 μs | 211.27 μs | 11.581 μs |  2.95 |    0.25 |   11.71 KB |        4.22 |
