```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 7.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  | 605.1 μs | 293.65 μs | 16.10 μs |  1.00 |    0.00 |  17.67 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 698.8 μs |  86.65 μs |  4.75 μs |  1.16 |    0.03 |  63.93 KB |        3.62 |
