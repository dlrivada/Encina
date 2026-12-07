```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    45.37 μs |  67.52 μs |  3.701 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   468.88 μs | 232.85 μs | 12.763 μs | 10.38 |    0.78 |  145.01 KB |       51.13 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,133.46 μs | 280.09 μs | 15.352 μs | 69.38 |    4.97 | 1329.25 KB |      468.72 |
| MarkAsProcessedAsync                |   134.51 μs | 206.33 μs | 11.309 μs |  2.98 |    0.30 |   11.84 KB |        4.17 |
