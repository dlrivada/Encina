```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.33GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error         | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|--------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    25.9703 ns |     2.1096 ns |  0.1156 ns |  0.84 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |     9.7060 ns |     3.6235 ns |  0.1986 ns |  0.32 |    0.01 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9584 ns |     0.0668 ns |  0.0037 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 1,920.4479 ns |   408.1221 ns | 22.3705 ns | 62.35 |    0.64 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    30.7998 ns |     1.1618 ns |  0.0637 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,452.2919 ns | 1,138.9438 ns | 62.4294 ns | 47.15 |    1.76 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 1,939.2833 ns |   189.6452 ns | 10.3951 ns | 62.96 |    0.31 | 0.1583 |    2680 B |          NA |
