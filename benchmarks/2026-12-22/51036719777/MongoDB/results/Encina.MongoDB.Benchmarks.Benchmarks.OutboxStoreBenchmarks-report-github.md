```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.35 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|---------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| AddAsync_Single                  | 216.2 μs | 114.0 μs |  6.25 μs |  1.00 |    0.00 | 1.2207 |      - |  20.69 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 528.2 μs | 201.1 μs | 11.02 μs |  2.44 |    0.08 | 5.3711 | 0.4883 |  93.48 KB |        4.52 |
