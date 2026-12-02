```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.44 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    48.22 μs |  31.61 μs |  1.733 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   464.73 μs | 390.74 μs | 21.418 μs |  9.65 |    0.49 |  145.32 KB |       51.24 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,217.72 μs | 655.24 μs | 35.916 μs | 66.79 |    2.22 | 1329.13 KB |      468.67 |
| MarkAsProcessedAsync                |   136.04 μs | 295.24 μs | 16.183 μs |  2.82 |    0.30 |   11.84 KB |        4.17 |
