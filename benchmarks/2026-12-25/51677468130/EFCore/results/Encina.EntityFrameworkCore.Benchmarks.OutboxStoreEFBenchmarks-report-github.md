```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                              | Mean        | Error     | StdDev     | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|-----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    73.89 μs |  3.699 μs |   5.305 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   603.97 μs | 16.125 μs |  22.605 μs |  8.21 |    0.61 |  141.82 KB |       51.14 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,893.12 μs | 74.058 μs | 108.554 μs | 52.93 |    3.72 | 1297.82 KB |      467.95 |
| MarkAsProcessedAsync                |   207.74 μs |  8.468 μs |  12.675 μs |  2.82 |    0.25 |   12.01 KB |        4.33 |
