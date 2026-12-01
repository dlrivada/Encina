```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.49 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| &#39;AddAsync single message&#39;           |    44.66 μs |  50.92 μs |  2.791 μs |  1.00 |    0.00 |    2.84 KB |        1.00 |
| &#39;GetPendingMessagesAsync batch=10&#39;  |   441.06 μs |  49.00 μs |  2.686 μs |  9.90 |    0.55 |  145.01 KB |       51.13 |
| &#39;GetPendingMessagesAsync batch=100&#39; | 3,129.02 μs | 494.23 μs | 27.091 μs | 70.25 |    3.94 | 1329.13 KB |      468.67 |
| MarkAsProcessedAsync                |   129.64 μs | 138.19 μs |  7.575 μs |  2.91 |    0.22 |   11.84 KB |        4.17 |
