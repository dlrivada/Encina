```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.42 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                           | Mean       | Error   | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|--------:|--------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  |   896.1 μs | 6.82 μs | 9.56 μs |  1.00 |    0.00 | 0.9766 |  17.59 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1,178.7 μs | 4.76 μs | 6.98 μs |  1.32 |    0.02 | 5.8594 | 125.54 KB |        7.14 |
