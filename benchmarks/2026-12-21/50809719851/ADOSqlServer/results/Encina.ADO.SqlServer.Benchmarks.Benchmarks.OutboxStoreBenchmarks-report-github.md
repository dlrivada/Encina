```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.35GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  |   780.0 μs | 639.5 μs | 35.05 μs |  1.00 |    0.00 | 0.9766 |  17.57 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1,043.4 μs | 535.9 μs | 29.37 μs |  1.34 |    0.06 | 5.8594 | 125.55 KB |        7.15 |
