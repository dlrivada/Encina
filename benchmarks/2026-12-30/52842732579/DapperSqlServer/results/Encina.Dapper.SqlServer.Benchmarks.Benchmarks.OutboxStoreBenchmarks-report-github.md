```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.07 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  |   950.1 μs | 947.7 μs | 51.95 μs |  1.00 |    0.00 | 0.9766 |  17.69 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1,014.4 μs | 243.3 μs | 13.34 μs |  1.07 |    0.05 | 3.9063 |  63.96 KB |        3.62 |
