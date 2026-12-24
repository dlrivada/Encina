```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.53 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|---------:|------:|-------:|----------:|------------:|
| AddAsync_Single                  | 559.8 μs | 242.41 μs | 13.29 μs |  1.00 |      - |   6.86 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 330.9 μs |  15.55 μs |  0.85 μs |  0.59 | 2.9297 |  48.54 KB |        7.08 |
