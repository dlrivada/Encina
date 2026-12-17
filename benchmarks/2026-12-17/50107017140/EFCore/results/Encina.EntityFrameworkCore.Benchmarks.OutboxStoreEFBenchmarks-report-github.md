```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.41 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error        | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|-------------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    78.96 μs |    284.75 μs |  15.61 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   739.25 μs |    582.14 μs |  31.91 μs |  9.63 |    1.82 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 5,145.26 μs | 12,055.17 μs | 660.78 μs | 67.04 |   14.54 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   296.35 μs |  1,082.65 μs |  59.34 μs |  3.86 |    0.99 |   11.71 KB |        4.22 |
