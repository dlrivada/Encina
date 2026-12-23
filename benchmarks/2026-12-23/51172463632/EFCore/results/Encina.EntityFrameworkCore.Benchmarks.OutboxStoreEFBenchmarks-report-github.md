```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.97 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean       | Error      | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |-----------:|-----------:|---------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |   117.8 μs |   413.5 μs | 22.67 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   640.2 μs |   399.0 μs | 21.87 μs |  5.57 |    0.96 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,003.5 μs | 1,257.2 μs | 68.91 μs | 34.86 |    5.92 | 1297.94 KB |      467.99 |
| MarkAsProcessedAsync                |   288.6 μs |   636.5 μs | 34.89 μs |  2.51 |    0.50 |   11.71 KB |        4.22 |
