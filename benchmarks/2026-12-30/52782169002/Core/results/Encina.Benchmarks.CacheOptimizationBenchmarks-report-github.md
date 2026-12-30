```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.34GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    25.9362 ns |   8.4766 ns |  0.4646 ns |  0.82 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |     9.3857 ns |   2.6166 ns |  0.1434 ns |  0.30 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9332 ns |   0.3382 ns |  0.0185 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 1,927.5124 ns | 780.7653 ns | 42.7964 ns | 61.20 |    1.25 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    31.4971 ns |   4.7094 ns |  0.2581 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,451.5169 ns | 779.2459 ns | 42.7131 ns | 46.09 |    1.22 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 1,958.6313 ns | 716.9414 ns | 39.2980 ns | 62.19 |    1.17 | 0.1564 |    2680 B |          NA |
