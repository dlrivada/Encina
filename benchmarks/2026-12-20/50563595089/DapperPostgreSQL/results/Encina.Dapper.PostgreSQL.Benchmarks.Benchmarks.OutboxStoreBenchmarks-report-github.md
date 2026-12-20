```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.55GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.01 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                           | Mean     | Error   | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|--------:|--------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 128.1 μs | 0.89 μs | 1.33 μs |  1.00 |    0.00 |      - |   5.07 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 270.8 μs | 0.82 μs | 1.20 μs |  2.12 |    0.02 | 0.4883 |  50.37 KB |        9.93 |
