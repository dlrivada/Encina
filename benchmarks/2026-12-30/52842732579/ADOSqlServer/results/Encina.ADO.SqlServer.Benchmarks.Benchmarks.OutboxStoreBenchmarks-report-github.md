```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|----------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  | 1.064 ms | 0.7148 ms | 0.0392 ms |  1.00 |    0.00 |  17.56 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1.111 ms | 0.1857 ms | 0.0102 ms |  1.04 |    0.03 | 125.55 KB |        7.15 |
