```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 7.78 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error    | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|---------:|---------:|------:|-------:|----------:|------------:|
| AddAsync_Single                  | 1,014.3 μs | 223.4 μs | 12.25 μs |  1.00 |      - |  17.55 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 |   832.5 μs | 194.9 μs | 10.68 μs |  0.82 | 0.9766 | 125.56 KB |        7.15 |
