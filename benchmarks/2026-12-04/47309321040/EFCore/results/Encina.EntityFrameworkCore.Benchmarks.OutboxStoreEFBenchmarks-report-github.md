```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.49 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    54.80 μs |  62.16 μs |  3.407 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   650.57 μs | 252.22 μs | 13.825 μs | 11.90 |    0.68 |  145.01 KB |       51.13 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,788.45 μs | 178.59 μs |  9.789 μs | 87.61 |    4.72 | 1329.13 KB |      468.67 |
| MarkAsProcessedAsync                |   165.92 μs | 191.39 μs | 10.491 μs |  3.04 |    0.23 |   11.84 KB |        4.17 |
