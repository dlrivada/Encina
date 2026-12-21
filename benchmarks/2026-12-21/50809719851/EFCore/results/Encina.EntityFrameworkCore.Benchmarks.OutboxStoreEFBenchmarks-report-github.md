```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error       | StdDev     | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|------------:|-----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    53.88 μs |    55.17 μs |   3.024 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   649.63 μs |   112.07 μs |   6.143 μs | 12.08 |    0.58 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,833.85 μs | 7,982.07 μs | 437.524 μs | 89.90 |    8.24 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   161.18 μs |   156.18 μs |   8.561 μs |  3.00 |    0.20 |   11.71 KB |        4.22 |
