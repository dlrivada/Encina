```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.92GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.64 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error       | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|------------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    56.75 μs |    65.10 μs |  3.568 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   700.83 μs |   800.29 μs | 43.867 μs | 12.38 |    0.96 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,657.51 μs | 1,113.47 μs | 61.033 μs | 82.30 |    4.65 | 1298.13 KB |      468.06 |
| MarkAsProcessedAsync                |   179.96 μs |   304.96 μs | 16.716 μs |  3.18 |    0.31 |   11.71 KB |        4.22 |
