```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error       | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|------------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 789.3 μs | 1,310.74 μs | 71.85 μs |  1.00 |    0.00 | 0.9766 |  17.68 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 762.8 μs |    70.51 μs |  3.86 μs |  0.97 |    0.08 | 3.9063 |  63.95 KB |        3.62 |
