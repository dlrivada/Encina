```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error       | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|------------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    41.48 μs |   165.38 μs |  9.065 μs |  1.03 |    0.26 |    2.86 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   556.63 μs | 1,155.06 μs | 63.312 μs | 13.81 |    2.72 |  146.57 KB |       51.26 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 2,942.38 μs | 1,319.22 μs | 72.311 μs | 73.01 |   12.49 | 1341.01 KB |      468.99 |
| MarkAsProcessedAsync                |   155.13 μs |   492.25 μs | 26.982 μs |  3.85 |    0.88 |   11.91 KB |        4.16 |
