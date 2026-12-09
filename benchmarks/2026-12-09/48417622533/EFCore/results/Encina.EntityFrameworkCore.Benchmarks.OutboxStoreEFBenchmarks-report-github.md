```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.12 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    89.62 μs |  17.71 μs |  0.971 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   702.43 μs | 675.87 μs | 37.046 μs |  7.84 |    0.37 |  141.94 KB |       51.18 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,960.01 μs | 975.74 μs | 53.483 μs | 44.19 |    0.66 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   223.18 μs | 244.73 μs | 13.414 μs |  2.49 |    0.13 |   11.71 KB |        4.22 |
