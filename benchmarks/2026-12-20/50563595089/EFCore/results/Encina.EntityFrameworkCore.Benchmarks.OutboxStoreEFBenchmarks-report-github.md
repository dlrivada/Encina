```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.6 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                              | Mean        | Error     | StdDev    | Ratio  | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|-------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    23.56 μs |  5.202 μs |  7.293 μs |   1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   329.98 μs | 10.770 μs | 15.098 μs |  15.04 |    3.64 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 2,317.36 μs | 26.884 μs | 37.688 μs | 105.62 |   25.15 | 1297.94 KB |      467.99 |
| MarkAsProcessedAsync                |    95.13 μs |  7.477 μs | 10.481 μs |   4.34 |    1.14 |   11.71 KB |        4.22 |
