```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    47.714 ns |   2.4638 ns |  0.1350 ns |  0.87 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    16.810 ns |   2.8347 ns |  0.1554 ns |  0.30 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.387 ns |   0.0841 ns |  0.0046 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,677.583 ns | 529.6107 ns | 29.0298 ns | 48.57 |    0.47 | 0.0305 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    55.127 ns |   2.6388 ns |  0.1446 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,137.921 ns | 193.6009 ns | 10.6119 ns | 38.78 |    0.19 | 0.0229 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,755.451 ns | 164.8732 ns |  9.0373 ns | 49.98 |    0.18 | 0.0305 |    2680 B |          NA |
