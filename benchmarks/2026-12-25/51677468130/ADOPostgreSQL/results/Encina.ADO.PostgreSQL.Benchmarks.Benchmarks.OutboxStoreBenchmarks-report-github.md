```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.05GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.14 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                           | Mean     | Error   | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|--------:|--------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 182.4 μs | 2.44 μs | 3.66 μs |  1.00 |    0.00 |      - |   5.31 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 383.3 μs | 6.07 μs | 9.09 μs |  2.10 |    0.06 | 0.4883 |  40.17 KB |        7.57 |
