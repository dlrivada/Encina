```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.29 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev   | Ratio | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|---------:|------:|----------:|------------:|
| AddAsync_Single                  | 913.8 μs | 302.42 μs | 16.58 μs |  1.00 |   6.93 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 516.9 μs |  75.24 μs |  4.12 μs |  0.57 |  48.63 KB |        7.02 |
