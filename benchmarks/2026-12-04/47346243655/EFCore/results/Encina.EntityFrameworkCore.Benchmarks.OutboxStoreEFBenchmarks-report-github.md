```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.5 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    54.32 μs |  60.90 μs |  3.338 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   636.69 μs | 348.96 μs | 19.128 μs | 11.75 |    0.68 |  145.01 KB |       51.13 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,801.73 μs | 218.20 μs | 11.960 μs | 88.61 |    4.61 | 1329.13 KB |      468.67 |
| MarkAsProcessedAsync                |   171.02 μs | 215.61 μs | 11.818 μs |  3.16 |    0.25 |   11.84 KB |        4.17 |
