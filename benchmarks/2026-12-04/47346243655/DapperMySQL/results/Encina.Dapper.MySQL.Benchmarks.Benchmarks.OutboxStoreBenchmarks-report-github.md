```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.75GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.85 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|--------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 459.1 μs | 168.50 μs | 9.24 μs |  1.00 |    0.00 |      - |    6.7 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 378.2 μs |  60.26 μs | 3.30 μs |  0.82 |    0.02 | 0.4883 |  51.19 KB |        7.64 |
