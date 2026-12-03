```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.47 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    59.36 μs | 148.81 μs |  8.157 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   688.05 μs | 575.57 μs | 31.549 μs | 11.74 |    1.46 |  145.13 KB |       51.17 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,714.18 μs | 537.81 μs | 29.479 μs | 80.42 |    9.49 | 1329.13 KB |      468.67 |
| MarkAsProcessedAsync                |   175.00 μs | 325.63 μs | 17.849 μs |  2.99 |    0.44 |   11.84 KB |        4.17 |
