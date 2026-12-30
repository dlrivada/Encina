```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.22 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|---------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    51.35 μs | 361.82 μs | 19.83 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   396.43 μs | 641.61 μs | 35.17 μs |  8.57 |    3.03 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 2,476.85 μs | 728.80 μs | 39.95 μs | 53.56 |   18.42 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   128.23 μs | 336.41 μs | 18.44 μs |  2.77 |    1.02 |   11.71 KB |        4.22 |
