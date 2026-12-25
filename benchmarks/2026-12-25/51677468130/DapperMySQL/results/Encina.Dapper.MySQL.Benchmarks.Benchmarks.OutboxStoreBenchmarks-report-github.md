```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.46GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.68 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                           | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 582.0 μs | 10.14 μs | 14.87 μs |  1.00 |    0.00 |      - |   6.64 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 350.1 μs |  6.77 μs | 10.13 μs |  0.60 |    0.02 | 2.9297 |   51.1 KB |        7.70 |
