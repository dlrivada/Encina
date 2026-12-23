```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    85.26 μs |  87.87 μs |  4.816 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   707.56 μs | 902.72 μs | 49.481 μs |  8.32 |    0.64 |  141.93 KB |       51.17 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,191.88 μs | 655.70 μs | 35.941 μs | 49.27 |    2.40 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   247.39 μs | 426.03 μs | 23.352 μs |  2.91 |    0.28 |   11.71 KB |        4.22 |
