```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.6 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    46.70 μs |  69.61 μs |  3.816 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   474.28 μs | 627.30 μs | 34.384 μs | 10.20 |    0.99 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,189.08 μs | 570.64 μs | 31.279 μs | 68.62 |    5.13 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   140.33 μs | 219.53 μs | 12.033 μs |  3.02 |    0.32 |   11.71 KB |        4.22 |
