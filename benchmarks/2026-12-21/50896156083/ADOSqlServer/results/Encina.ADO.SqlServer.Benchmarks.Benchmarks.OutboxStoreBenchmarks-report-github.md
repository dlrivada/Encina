```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|----------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  | 1.107 ms | 0.4532 ms | 0.0248 ms |  1.00 |    0.00 |  17.56 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1.162 ms | 0.2147 ms | 0.0118 ms |  1.05 |    0.02 | 125.54 KB |        7.15 |
