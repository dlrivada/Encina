```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 8.11 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                           | Mean     | Error   | StdDev  | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |---------:|--------:|--------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  | 593.3 μs | 6.12 μs | 9.17 μs |  1.00 |    0.00 |   17.7 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 690.8 μs | 4.86 μs | 7.28 μs |  1.16 |    0.02 |  63.95 KB |        3.61 |
