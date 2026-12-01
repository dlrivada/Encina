```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.01 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|---------:|--------:|------:|-------:|----------:|------------:|
| AddAsync_Single                  |   815.6 μs | 88.49 μs | 4.85 μs |  1.00 | 0.9766 |  17.59 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1,212.4 μs | 55.53 μs | 3.04 μs |  1.49 | 5.8594 | 125.58 KB |        7.14 |
