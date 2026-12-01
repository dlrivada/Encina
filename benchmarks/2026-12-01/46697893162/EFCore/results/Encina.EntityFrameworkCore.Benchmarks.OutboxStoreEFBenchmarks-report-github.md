```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.44 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error       | StdDev     | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|------------:|-----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    73.52 μs |   116.58 μs |   6.390 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   596.37 μs |   603.26 μs |  33.067 μs |  8.15 |    0.75 |  145.32 KB |       51.24 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,477.39 μs | 3,662.16 μs | 200.735 μs | 47.55 |    4.42 | 1329.25 KB |      468.72 |
| MarkAsProcessedAsync                |   206.84 μs |   239.99 μs |  13.155 μs |  2.83 |    0.27 |   11.84 KB |        4.17 |
