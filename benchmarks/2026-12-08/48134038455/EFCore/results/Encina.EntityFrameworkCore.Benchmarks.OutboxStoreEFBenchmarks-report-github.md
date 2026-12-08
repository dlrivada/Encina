```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.63 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    48.52 μs |  89.42 μs |  4.901 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   463.04 μs | 183.93 μs | 10.082 μs |  9.61 |    0.90 |  145.01 KB |       51.13 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,123.40 μs | 562.43 μs | 30.828 μs | 64.83 |    5.99 | 1329.13 KB |      468.67 |
| MarkAsProcessedAsync                |   134.43 μs | 140.02 μs |  7.675 μs |  2.79 |    0.29 |   11.84 KB |        4.17 |
