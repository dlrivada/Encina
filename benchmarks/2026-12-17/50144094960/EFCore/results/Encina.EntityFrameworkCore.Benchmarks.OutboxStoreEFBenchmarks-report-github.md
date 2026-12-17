```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    50.27 μs | 170.14 μs |  9.326 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   451.66 μs | 320.03 μs | 17.542 μs |  9.19 |    1.47 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,130.44 μs | 365.88 μs | 20.055 μs | 63.68 |    9.93 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   169.74 μs | 182.71 μs | 10.015 μs |  3.45 |    0.57 |   11.71 KB |        4.22 |
