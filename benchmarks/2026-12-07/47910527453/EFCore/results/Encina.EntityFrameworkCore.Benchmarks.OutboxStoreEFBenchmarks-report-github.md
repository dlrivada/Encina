```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.71 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|---------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    61.41 μs | 219.67 μs | 12.04 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   689.32 μs | 508.73 μs | 27.89 μs | 11.50 |    1.87 |  145.13 KB |       51.17 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 5,127.28 μs | 894.72 μs | 49.04 μs | 85.54 |   13.61 | 1329.13 KB |      468.67 |
| MarkAsProcessedAsync                |   195.67 μs | 440.01 μs | 24.12 μs |  3.26 |    0.63 |   11.84 KB |        4.17 |
