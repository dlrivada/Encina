```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.41 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                           | Mean     | Error   | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|--------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| AddAsync_Single                  | 542.2 μs | 8.10 μs | 11.62 μs |  1.00 |    0.00 | 0.9766 |      - |  17.58 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 639.7 μs | 5.41 μs |  7.93 μs |  1.18 |    0.03 | 6.8359 | 0.9766 | 125.58 KB |        7.14 |
