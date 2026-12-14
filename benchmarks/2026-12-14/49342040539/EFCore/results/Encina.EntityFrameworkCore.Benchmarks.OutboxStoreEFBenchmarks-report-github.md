```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    58.74 μs |  63.45 μs |  3.478 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   612.64 μs | 784.65 μs | 43.009 μs | 10.45 |    0.83 |  141.93 KB |       51.17 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,047.85 μs | 523.79 μs | 28.710 μs | 69.07 |    3.59 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   168.81 μs | 194.25 μs | 10.648 μs |  2.88 |    0.22 |   11.71 KB |        4.22 |
