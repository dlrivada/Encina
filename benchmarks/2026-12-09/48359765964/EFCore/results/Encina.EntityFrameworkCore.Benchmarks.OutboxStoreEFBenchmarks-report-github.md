```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error       | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|------------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    58.69 μs |    76.95 μs |  4.218 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   652.44 μs |   542.17 μs | 29.718 μs | 11.15 |    0.82 |  142.24 KB |       51.29 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,687.47 μs | 1,280.20 μs | 70.172 μs | 80.14 |    5.10 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   200.10 μs |   729.02 μs | 39.960 μs |  3.42 |    0.63 |   11.83 KB |        4.26 |
