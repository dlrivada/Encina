```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.85GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.32 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 444.5 μs | 221.90 μs | 12.16 μs |  1.00 |    0.00 |      - |   6.61 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 373.9 μs |  78.16 μs |  4.28 μs |  0.84 |    0.02 | 0.4883 |  51.11 KB |        7.73 |
