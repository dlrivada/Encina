```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.44 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error        | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|-------------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    37.26 μs |    208.89 μs |  11.45 μs |  1.00 |    0.00 |    2.86 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   369.34 μs |    410.60 μs |  22.51 μs | 10.54 |    2.75 |  146.34 KB |       51.18 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,065.10 μs | 13,542.64 μs | 742.32 μs | 87.47 |   29.20 | 1341.01 KB |      468.99 |
| MarkAsProcessedAsync                |   103.06 μs |    237.80 μs |  13.03 μs |  2.94 |    0.82 |   11.91 KB |        4.16 |
