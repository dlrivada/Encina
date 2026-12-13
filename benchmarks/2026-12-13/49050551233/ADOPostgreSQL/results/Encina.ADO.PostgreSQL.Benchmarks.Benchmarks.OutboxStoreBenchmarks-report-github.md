```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                           | Mean     | Error   | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|--------:|--------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 113.3 μs | 1.04 μs | 1.52 μs |  1.00 |    0.00 | 0.2441 |   5.31 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 261.3 μs | 3.34 μs | 5.01 μs |  2.31 |    0.05 | 2.4414 |  40.14 KB |        7.56 |
