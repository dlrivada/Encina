```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.73GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.51 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                              | Mean        | Error     | StdDev     | Median      | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|-----------:|------------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    53.47 μs |  2.997 μs |   4.298 μs |    51.80 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   643.21 μs | 11.949 μs |  16.356 μs |   644.27 μs | 12.10 |    0.91 |  145.01 KB |       51.13 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,577.78 μs | 85.034 μs | 124.642 μs | 4,664.75 μs | 86.09 |    6.56 | 1329.13 KB |      468.67 |
| MarkAsProcessedAsync                |   156.66 μs |  1.840 μs |   2.393 μs |   155.93 μs |  2.95 |    0.21 |   11.84 KB |        4.17 |
