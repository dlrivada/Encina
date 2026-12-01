```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.49 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|---------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    84.27 μs | 194.14 μs | 10.64 μs |  1.00 |    0.00 |    2.86 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   668.90 μs | 301.77 μs | 16.54 μs |  8.02 |    0.87 |  146.78 KB |       51.33 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,152.59 μs | 288.51 μs | 15.81 μs | 49.79 |    5.29 | 1341.01 KB |      468.99 |
| MarkAsProcessedAsync                |   221.75 μs | 468.51 μs | 25.68 μs |  2.66 |    0.39 |   11.91 KB |        4.16 |
