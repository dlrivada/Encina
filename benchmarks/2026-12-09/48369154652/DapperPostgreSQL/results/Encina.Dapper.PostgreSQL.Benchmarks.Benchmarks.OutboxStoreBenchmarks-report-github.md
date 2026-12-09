```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.06 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error    | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|---------:|--------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 125.9 μs | 18.69 μs | 1.02 μs |  1.00 |    0.00 |      - |   5.07 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 272.0 μs | 15.63 μs | 0.86 μs |  2.16 |    0.02 | 0.4883 |  50.36 KB |        9.93 |
