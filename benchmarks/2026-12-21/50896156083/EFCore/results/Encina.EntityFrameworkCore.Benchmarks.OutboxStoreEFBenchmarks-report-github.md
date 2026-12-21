```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error       | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|------------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    49.18 μs |    98.40 μs |  5.394 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   535.95 μs |   787.08 μs | 43.143 μs | 10.98 |    1.30 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,207.79 μs | 1,009.55 μs | 55.337 μs | 65.75 |    6.34 | 1297.97 KB |      468.00 |
| MarkAsProcessedAsync                |   137.99 μs |   394.40 μs | 21.619 μs |  2.83 |    0.47 |   11.71 KB |        4.22 |
