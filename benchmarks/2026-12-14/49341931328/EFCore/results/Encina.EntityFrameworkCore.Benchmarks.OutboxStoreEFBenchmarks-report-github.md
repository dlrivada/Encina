```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.47GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error       | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|------------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    77.08 μs |   107.43 μs |  5.889 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   798.09 μs |   931.02 μs | 51.033 μs | 10.40 |    0.92 |  141.97 KB |       51.19 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,602.17 μs | 1,017.38 μs | 55.766 μs | 59.95 |    4.18 | 1297.97 KB |      468.00 |
| MarkAsProcessedAsync                |   214.04 μs |   442.10 μs | 24.233 μs |  2.79 |    0.33 |   11.71 KB |        4.22 |
