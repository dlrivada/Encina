```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    33.384 ns |   5.8260 ns |  0.3193 ns |  0.78 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    11.586 ns |   2.5578 ns |  0.1402 ns |  0.27 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.126 ns |   0.0172 ns |  0.0009 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,536.781 ns | 870.3920 ns | 47.7091 ns | 59.52 |    0.98 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    42.624 ns |   2.5836 ns |  0.1416 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,914.690 ns | 389.0259 ns | 21.3238 ns | 44.92 |    0.45 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,649.130 ns |  39.6978 ns |  2.1760 ns | 62.15 |    0.18 | 0.1564 |    2680 B |          NA |
