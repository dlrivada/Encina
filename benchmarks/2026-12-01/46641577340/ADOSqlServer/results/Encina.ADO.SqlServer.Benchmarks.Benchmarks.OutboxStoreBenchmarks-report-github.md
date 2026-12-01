```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.41GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 8.75 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|--------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 583.5 μs | 148.22 μs | 8.12 μs |  1.00 |    0.00 |      - |  17.64 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 807.7 μs |  79.14 μs | 4.34 μs |  1.38 |    0.02 | 0.9766 | 125.65 KB |        7.12 |
