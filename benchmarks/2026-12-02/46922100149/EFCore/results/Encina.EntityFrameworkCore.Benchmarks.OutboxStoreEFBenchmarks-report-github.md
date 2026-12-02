```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.45 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|---------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    97.82 μs | 240.07 μs | 13.16 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   613.29 μs | 611.54 μs | 33.52 μs |  6.35 |    0.82 |  145.01 KB |       51.13 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 4,297.17 μs | 690.48 μs | 37.85 μs | 44.48 |    5.32 | 1329.13 KB |      468.67 |
| MarkAsProcessedAsync                |   333.26 μs | 677.88 μs | 37.16 μs |  3.45 |    0.53 |   11.84 KB |        4.17 |
