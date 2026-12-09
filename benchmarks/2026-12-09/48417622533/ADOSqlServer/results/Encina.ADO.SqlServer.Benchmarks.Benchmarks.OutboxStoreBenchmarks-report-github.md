```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.91GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|----------:|------:|----------:|------------:|
| AddAsync_Single                  | 1.043 ms | 0.2168 ms | 0.0119 ms |  1.00 |  17.56 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1.104 ms | 0.0979 ms | 0.0054 ms |  1.06 | 125.52 KB |        7.15 |
