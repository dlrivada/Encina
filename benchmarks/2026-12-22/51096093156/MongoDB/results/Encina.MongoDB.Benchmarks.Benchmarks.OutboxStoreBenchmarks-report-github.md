```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.57GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error    | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|---------:|--------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 413.1 μs | 91.56 μs | 5.02 μs |  1.00 |    0.00 | 0.9766 |  20.69 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 933.3 μs | 61.91 μs | 3.39 μs |  2.26 |    0.02 | 4.8828 |  93.48 KB |        4.52 |
