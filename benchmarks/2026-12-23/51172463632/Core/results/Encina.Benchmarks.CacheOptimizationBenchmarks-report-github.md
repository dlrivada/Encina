```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    33.484 ns |   6.2586 ns |  0.3431 ns |  0.79 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    11.650 ns |   4.0639 ns |  0.2228 ns |  0.27 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.126 ns |   0.0440 ns |  0.0024 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,512.577 ns | 572.3255 ns | 31.3711 ns | 59.22 |    0.68 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    42.431 ns |   3.3695 ns |  0.1847 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,928.575 ns | 708.6832 ns | 38.8453 ns | 45.45 |    0.81 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,737.052 ns | 306.3426 ns | 16.7917 ns | 64.51 |    0.42 | 0.1564 |    2680 B |          NA |
