```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    45.41 μs |  55.19 μs |  3.025 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   464.42 μs | 534.72 μs | 29.310 μs | 10.26 |    0.82 |  145.23 KB |       51.21 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,198.48 μs | 827.87 μs | 45.378 μs | 70.64 |    4.17 | 1329.13 KB |      468.67 |
| MarkAsProcessedAsync                |   138.56 μs | 166.61 μs |  9.133 μs |  3.06 |    0.25 |   11.84 KB |        4.17 |
