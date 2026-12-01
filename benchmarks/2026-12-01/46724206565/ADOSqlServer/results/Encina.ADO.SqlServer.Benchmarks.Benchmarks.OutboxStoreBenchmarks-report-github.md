```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.99 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev  | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|--------:|------:|--------:|-------:|-------:|----------:|------------:|
| AddAsync_Single                  | 648.1 μs | 168.45 μs | 9.23 μs |  1.00 |    0.00 | 0.9766 |      - |  17.66 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 881.2 μs |  39.03 μs | 2.14 μs |  1.36 |    0.02 | 6.8359 | 0.9766 | 125.63 KB |        7.12 |
