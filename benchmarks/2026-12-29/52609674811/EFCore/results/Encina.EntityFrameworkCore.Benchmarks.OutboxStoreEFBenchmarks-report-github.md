```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.81GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    65.28 μs | 138.62 μs |  7.598 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   605.78 μs | 646.07 μs | 35.414 μs |  9.36 |    1.02 |  141.97 KB |       51.19 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,030.79 μs | 290.95 μs | 15.948 μs | 62.28 |    5.98 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   169.65 μs | 166.94 μs |  9.151 μs |  2.62 |    0.28 |   11.71 KB |        4.22 |
