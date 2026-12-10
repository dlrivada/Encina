```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.6 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|----------:|---------:|------:|-------:|----------:|------------:|
| AddAsync_Single                  |   887.1 μs |  34.59 μs |  1.90 μs |  1.00 | 0.9766 |  17.57 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1,231.8 μs | 187.34 μs | 10.27 μs |  1.39 | 5.8594 | 125.56 KB |        7.15 |
