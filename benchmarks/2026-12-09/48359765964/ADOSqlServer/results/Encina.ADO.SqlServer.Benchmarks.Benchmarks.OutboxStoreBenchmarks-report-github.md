```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 974.7 μs | 3,948.36 μs | 216.42 μs |  1.00 |    0.00 | 0.9766 |  17.56 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 893.3 μs |    90.73 μs |   4.97 μs |  0.95 |    0.20 | 6.8359 | 125.56 KB |        7.15 |
