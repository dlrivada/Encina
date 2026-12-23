```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.21 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|---------:|------:|-------:|----------:|------------:|
| AddAsync_Single                  | 525.0 μs | 241.74 μs | 13.25 μs |  1.00 |      - |    6.6 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 292.4 μs |  89.01 μs |  4.88 μs |  0.56 | 2.9297 |   51.1 KB |        7.74 |
