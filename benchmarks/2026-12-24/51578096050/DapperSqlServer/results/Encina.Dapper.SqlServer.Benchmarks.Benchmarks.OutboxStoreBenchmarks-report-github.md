```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  |   926.9 μs | 336.36 μs | 18.44 μs |  1.00 |    0.00 | 0.9766 |  17.69 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1,038.1 μs |  98.83 μs |  5.42 μs |  1.12 |    0.02 | 3.9063 |  63.97 KB |        3.62 |
