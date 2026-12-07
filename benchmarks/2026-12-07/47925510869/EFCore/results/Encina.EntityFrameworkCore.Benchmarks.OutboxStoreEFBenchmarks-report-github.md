```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.7 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error       | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|------------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    60.26 μs |    85.17 μs |  4.669 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   623.90 μs |   302.65 μs | 16.589 μs | 10.40 |    0.76 |  145.01 KB |       51.13 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,158.68 μs | 1,031.51 μs | 56.540 μs | 69.30 |    4.86 | 1329.13 KB |      468.67 |
| MarkAsProcessedAsync                |   170.66 μs |   125.83 μs |  6.897 μs |  2.84 |    0.22 |   11.84 KB |        4.17 |
