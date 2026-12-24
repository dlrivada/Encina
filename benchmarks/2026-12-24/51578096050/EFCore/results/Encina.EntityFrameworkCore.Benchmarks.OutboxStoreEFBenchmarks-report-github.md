```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.99 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    83.87 μs | 174.92 μs |  9.588 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   655.08 μs | 556.57 μs | 30.508 μs |  7.88 |    0.85 |  142.12 KB |       51.24 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,946.73 μs | 884.67 μs | 48.492 μs | 47.47 |    4.78 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   232.51 μs | 274.92 μs | 15.069 μs |  2.80 |    0.32 |   11.71 KB |        4.22 |
