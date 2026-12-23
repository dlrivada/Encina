```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.61 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error       | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|------------:|---------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    35.96 μs |   256.61 μs | 14.07 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   380.51 μs |   795.55 μs | 43.61 μs | 11.70 |    4.00 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 2,391.82 μs | 1,077.17 μs | 59.04 μs | 73.56 |   24.01 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   113.67 μs |   655.93 μs | 35.95 μs |  3.50 |    1.52 |   11.71 KB |        4.22 |
