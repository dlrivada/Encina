```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.32GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 8.71 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|--------:|------:|-------:|----------:|------------:|
| AddAsync_Single                  | 587.0 μs | 101.97 μs | 5.59 μs |  1.00 |      - |  17.65 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 806.5 μs |  85.53 μs | 4.69 μs |  1.37 | 0.9766 | 125.64 KB |        7.12 |
