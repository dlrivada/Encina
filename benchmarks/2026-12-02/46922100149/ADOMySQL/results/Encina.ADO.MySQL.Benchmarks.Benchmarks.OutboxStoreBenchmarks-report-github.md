```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.44GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.9 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|--------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 435.4 μs | 174.03 μs | 9.54 μs |  1.00 |    0.00 |      - |   6.93 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 392.5 μs |  35.85 μs | 1.97 μs |  0.90 |    0.02 | 0.4883 |  48.64 KB |        7.02 |
