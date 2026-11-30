```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error       | StdDev     | Ratio   | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|------------:|-----------:|--------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    33.3005 ns |   4.2328 ns |  0.2320 ns |   1.018 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    10.5188 ns |   2.5242 ns |  0.1384 ns |   0.322 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     0.0199 ns |   0.0023 ns |  0.0001 ns |   0.001 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,612.1437 ns | 575.4088 ns | 31.5401 ns | 110.404 |    0.85 | 0.1678 |    2856 B |          NA |
| Cache_GetOrAdd_Direct          |    32.7177 ns |   1.0115 ns |  0.0554 ns |   1.000 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,923.2533 ns | 139.7668 ns |  7.6611 ns |  89.348 |    0.24 | 0.1297 |    2232 B |          NA |
| Send_Query_CacheHit            | 3,813.7661 ns | 704.0859 ns | 38.5933 ns | 116.566 |    1.04 | 0.1678 |    2832 B |          NA |
