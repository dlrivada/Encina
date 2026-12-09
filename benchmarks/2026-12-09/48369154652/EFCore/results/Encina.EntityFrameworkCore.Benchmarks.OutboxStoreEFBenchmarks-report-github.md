```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error       | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|------------:|---------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    75.41 μs |   212.80 μs | 11.66 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   653.63 μs |   498.99 μs | 27.35 μs |  8.82 |    1.30 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,593.21 μs | 1,195.73 μs | 65.54 μs | 61.96 |    8.87 | 1298.13 KB |      468.06 |
| MarkAsProcessedAsync                |   226.33 μs |   285.86 μs | 15.67 μs |  3.05 |    0.47 |   11.71 KB |        4.22 |
