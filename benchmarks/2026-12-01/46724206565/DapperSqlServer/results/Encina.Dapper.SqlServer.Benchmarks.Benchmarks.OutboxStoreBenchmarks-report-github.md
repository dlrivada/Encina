```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.9 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error        | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|-------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 1,737.8 μs | 13,984.96 μs | 766.56 μs |  1.00 |    0.00 |      - |  17.78 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 |   770.7 μs |     61.72 μs |   3.38 μs |  0.51 |    0.20 | 3.9063 |  64.06 KB |        3.60 |
