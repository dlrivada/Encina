```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.88 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  |   946.7 μs | 263.0 μs | 14.41 μs |  1.00 |    0.00 | 0.9766 |  17.73 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1,061.7 μs | 345.3 μs | 18.93 μs |  1.12 |    0.02 | 3.9063 |  63.96 KB |        3.61 |
