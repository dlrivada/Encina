```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.05GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.12 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                           | Mean     | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|--------------------------------- |---------:|----------:|----------:|------:|--------:|----------:|------------:|
| AddAsync_Single                  | 1.037 ms | 0.0127 ms | 0.0190 ms |  1.00 |    0.00 |  17.67 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1.111 ms | 0.0057 ms | 0.0086 ms |  1.07 |    0.02 | 125.65 KB |        7.11 |
