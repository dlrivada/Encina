```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.03 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    74.50 μs | 116.11 μs |  6.364 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   527.31 μs | 202.49 μs | 11.099 μs |  7.11 |    0.56 |  142.05 KB |       51.22 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,039.56 μs | 162.23 μs |  8.892 μs | 41.01 |    3.13 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   211.29 μs | 326.79 μs | 17.912 μs |  2.85 |    0.30 |   11.71 KB |        4.22 |
