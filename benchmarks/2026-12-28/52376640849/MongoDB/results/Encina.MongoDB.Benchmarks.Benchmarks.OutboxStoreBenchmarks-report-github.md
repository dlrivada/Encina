```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.34 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error       | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|------------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 412.9 μs |    49.73 μs |  2.73 μs |  1.00 |    0.00 | 0.9766 |  20.69 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 971.9 μs | 1,101.84 μs | 60.40 μs |  2.35 |    0.13 | 4.8828 |  93.59 KB |        4.52 |
