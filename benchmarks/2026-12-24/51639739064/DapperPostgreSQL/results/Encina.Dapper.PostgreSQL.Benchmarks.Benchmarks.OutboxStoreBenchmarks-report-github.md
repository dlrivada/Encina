```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.32 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 182.1 μs |   4.40 μs |  0.24 μs |  1.00 |    0.00 |      - |   5.08 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 378.7 μs | 394.56 μs | 21.63 μs |  2.08 |    0.10 | 0.4883 |  50.38 KB |        9.91 |
