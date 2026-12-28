```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    53.11 μs |  53.73 μs |  2.945 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   712.33 μs | 469.36 μs | 25.727 μs | 13.44 |    0.77 |  141.94 KB |       51.18 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,926.10 μs | 796.38 μs | 43.652 μs | 92.95 |    4.49 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   168.77 μs | 423.03 μs | 23.188 μs |  3.18 |    0.41 |   11.71 KB |        4.22 |
