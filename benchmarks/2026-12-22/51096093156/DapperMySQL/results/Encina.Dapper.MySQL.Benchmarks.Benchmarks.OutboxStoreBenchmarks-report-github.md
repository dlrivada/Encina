```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|--------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 442.1 μs | 170.91 μs | 9.37 μs |  1.00 |    0.00 |      - |    6.6 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 377.4 μs |  32.33 μs | 1.77 μs |  0.85 |    0.02 | 0.4883 |   51.1 KB |        7.74 |
