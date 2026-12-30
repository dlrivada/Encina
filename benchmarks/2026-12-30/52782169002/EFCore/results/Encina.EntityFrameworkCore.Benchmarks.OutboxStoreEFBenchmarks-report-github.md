```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    77.95 μs |  83.44 μs |  4.574 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   660.84 μs | 378.69 μs | 20.757 μs |  8.50 |    0.50 |  141.94 KB |       51.18 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,133.47 μs | 730.30 μs | 40.030 μs | 53.16 |    2.82 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   257.46 μs | 464.19 μs | 25.444 μs |  3.31 |    0.33 |   11.71 KB |        4.22 |
