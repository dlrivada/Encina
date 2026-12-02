```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.44 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    46.74 μs |  43.75 μs |  2.398 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   481.40 μs | 667.00 μs | 36.560 μs | 10.32 |    0.82 |  145.16 KB |       51.18 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,121.14 μs | 191.43 μs | 10.493 μs | 66.89 |    2.94 | 1329.45 KB |      468.79 |
| MarkAsProcessedAsync                |   138.21 μs | 243.31 μs | 13.337 μs |  2.96 |    0.28 |   11.84 KB |        4.17 |
