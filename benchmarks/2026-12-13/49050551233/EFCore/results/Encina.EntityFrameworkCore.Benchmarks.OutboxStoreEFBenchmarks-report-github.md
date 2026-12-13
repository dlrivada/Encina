```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.43GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                              | Mean        | Error     | StdDev    | Median      | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    67.82 μs |  2.003 μs |  2.872 μs |    67.47 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   490.71 μs |  8.608 μs | 12.884 μs |   494.71 μs |  7.25 |    0.35 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 2,926.19 μs | 44.716 μs | 65.544 μs | 2,887.08 μs | 43.22 |    2.02 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   186.17 μs |  7.197 μs | 10.549 μs |   182.53 μs |  2.75 |    0.19 |   11.71 KB |        4.22 |
