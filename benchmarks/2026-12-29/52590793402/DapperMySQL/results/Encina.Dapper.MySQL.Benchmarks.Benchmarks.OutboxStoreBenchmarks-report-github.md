```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.03GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|--------:|------:|-------:|----------:|------------:|
| AddAsync_Single                  | 731.5 μs | 180.69 μs | 9.90 μs |  1.00 |      - |   6.64 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 614.5 μs |  96.79 μs | 5.31 μs |  0.84 | 2.9297 |  51.13 KB |        7.70 |
