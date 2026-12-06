```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.29 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                           | Mean     | Error   | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|--------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| AddAsync_Single                  | 214.0 μs | 4.76 μs |  7.12 μs |  1.00 |    0.00 | 1.2207 |      - |  20.78 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 488.9 μs | 9.61 μs | 14.08 μs |  2.29 |    0.10 | 5.3711 | 0.4883 |  93.58 KB |        4.50 |
