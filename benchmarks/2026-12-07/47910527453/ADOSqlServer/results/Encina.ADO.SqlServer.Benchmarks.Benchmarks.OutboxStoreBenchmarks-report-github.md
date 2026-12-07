```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error       | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|------------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| AddAsync_Single                  | 710.0 μs | 1,053.90 μs | 57.77 μs |  1.00 |    0.00 | 0.9766 |      - |  17.66 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 879.4 μs |    23.04 μs |  1.26 μs |  1.24 |    0.09 | 6.8359 | 0.9766 | 125.66 KB |        7.12 |
