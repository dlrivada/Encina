```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.95GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    32.97 μs | 138.79 μs |  7.608 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   380.87 μs | 527.49 μs | 28.913 μs | 12.01 |    2.74 |  142.09 KB |       51.23 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 2,464.10 μs | 423.45 μs | 23.211 μs | 77.72 |   16.96 | 1298.05 KB |      468.03 |
| MarkAsProcessedAsync                |   135.87 μs | 756.39 μs | 41.460 μs |  4.29 |    1.49 |   12.02 KB |        4.34 |
