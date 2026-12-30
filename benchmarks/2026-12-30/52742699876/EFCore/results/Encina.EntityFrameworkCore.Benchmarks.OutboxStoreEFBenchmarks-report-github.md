```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.25 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error       | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|------------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    53.97 μs |   289.22 μs |  15.85 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   383.86 μs |   822.46 μs |  45.08 μs |  7.64 |    2.48 |  142.13 KB |       51.25 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 2,630.74 μs | 1,978.69 μs | 108.46 μs | 52.37 |   16.15 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   158.62 μs |   623.33 μs |  34.17 μs |  3.16 |    1.14 |   11.71 KB |        4.22 |
