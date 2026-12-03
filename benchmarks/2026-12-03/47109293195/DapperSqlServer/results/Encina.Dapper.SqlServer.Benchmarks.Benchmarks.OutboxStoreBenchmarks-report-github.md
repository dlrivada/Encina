```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.9 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error       | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|------------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 813.1 μs | 1,228.63 μs | 67.35 μs |  1.00 |    0.00 | 0.9766 |  17.78 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 770.9 μs |    33.64 μs |  1.84 μs |  0.95 |    0.07 | 3.9063 |  64.04 KB |        3.60 |
