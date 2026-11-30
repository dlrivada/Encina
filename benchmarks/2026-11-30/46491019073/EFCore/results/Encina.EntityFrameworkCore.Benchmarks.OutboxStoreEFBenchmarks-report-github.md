```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.51 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|----------:|------------:|
| &#39;AddAsync single message&#39;           |    51.34 μs | 128.03 μs |  7.018 μs |  1.00 |    0.00 |   2.86 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   501.34 μs | 238.59 μs | 13.078 μs |  9.90 |    1.29 | 146.34 KB |       51.18 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,606.08 μs | 377.92 μs | 20.715 μs | 71.20 |    9.12 | 1341.3 KB |      469.09 |
| MarkAsProcessedAsync                |   153.16 μs | 465.32 μs | 25.506 μs |  3.02 |    0.59 |  11.91 KB |        4.16 |
