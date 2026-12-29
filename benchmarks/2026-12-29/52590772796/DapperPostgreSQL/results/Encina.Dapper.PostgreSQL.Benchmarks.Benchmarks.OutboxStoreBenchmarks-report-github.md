```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.42GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.72 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| AddAsync_Single                  | 120.2 μs |  44.44 μs |  2.44 μs |  1.00 |    0.00 | 0.2441 |      - |   5.08 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 253.4 μs | 199.74 μs | 10.95 μs |  2.11 |    0.09 | 2.9297 | 0.2441 |  50.39 KB |        9.92 |
