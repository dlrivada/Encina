```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.12 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev   | Ratio | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|---------:|------:|----------:|------------:|
| AddAsync_Single                  | 920.3 μs | 201.33 μs | 11.04 μs |  1.00 |    6.7 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 509.6 μs |  54.40 μs |  2.98 μs |  0.55 |  51.19 KB |        7.64 |
