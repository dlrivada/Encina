```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.35GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.75 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|--------:|------:|-------:|----------:|------------:|
| AddAsync_Single                  | 718.5 μs | 160.41 μs | 8.79 μs |  1.00 |      - |   6.61 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 446.7 μs |  70.84 μs | 3.88 μs |  0.62 | 0.4883 |   51.1 KB |        7.74 |
