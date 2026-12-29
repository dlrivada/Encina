```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.46GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error       | StdDev     | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|------------:|-----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    35.70 μs |    64.19 μs |   3.518 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   394.53 μs | 2,190.04 μs | 120.044 μs | 11.13 |    3.10 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 2,232.58 μs |   603.57 μs |  33.084 μs | 62.96 |    5.65 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   117.14 μs |   388.83 μs |  21.313 μs |  3.30 |    0.60 |   11.71 KB |        4.22 |
