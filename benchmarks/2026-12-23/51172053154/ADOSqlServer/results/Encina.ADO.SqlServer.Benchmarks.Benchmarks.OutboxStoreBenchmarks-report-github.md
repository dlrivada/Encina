```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.08 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error       | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|------------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| AddAsync_Single                  | 538.5 μs |    69.86 μs |  3.83 μs |  1.00 |    0.00 | 0.9766 |      - |  17.59 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 668.1 μs | 1,218.20 μs | 66.77 μs |  1.24 |    0.11 | 6.8359 | 0.9766 | 125.57 KB |        7.14 |
