```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    29.02 μs | 120.12 μs |  6.584 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   322.22 μs | 318.94 μs | 17.482 μs | 11.54 |    2.55 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 2,294.86 μs | 859.58 μs | 47.117 μs | 82.17 |   17.81 | 1297.94 KB |      467.99 |
| MarkAsProcessedAsync                |   101.80 μs | 286.63 μs | 15.711 μs |  3.65 |    0.93 |   11.71 KB |        4.22 |
