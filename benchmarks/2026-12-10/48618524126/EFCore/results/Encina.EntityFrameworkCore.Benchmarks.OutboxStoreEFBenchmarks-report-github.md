```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 0.80GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.1 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    96.89 μs | 325.20 μs | 17.825 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   776.82 μs | 984.33 μs | 53.954 μs |  8.21 |    1.46 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,696.63 μs |  70.71 μs |  3.876 μs | 49.64 |    8.31 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   302.13 μs | 709.49 μs | 38.889 μs |  3.19 |    0.64 |   11.71 KB |        4.22 |
