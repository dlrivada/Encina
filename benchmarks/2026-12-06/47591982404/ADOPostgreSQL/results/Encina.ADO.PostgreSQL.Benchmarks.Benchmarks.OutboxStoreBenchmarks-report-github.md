```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                           | Mean     | Error   | StdDev  | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|--------:|--------:|------:|--------:|-------:|-------:|----------:|------------:|
| AddAsync_Single                  | 114.8 μs | 0.70 μs | 1.00 μs |  1.00 |    0.00 | 0.2441 |      - |    5.4 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 245.4 μs | 3.96 μs | 5.80 μs |  2.14 |    0.05 | 2.4414 | 0.2441 |  40.26 KB |        7.46 |
