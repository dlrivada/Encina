```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error       | StdDev     | Ratio   | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|------------:|-----------:|--------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    33.3998 ns |   5.3539 ns |  0.2935 ns |   1.015 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    10.8290 ns |   2.7866 ns |  0.1527 ns |   0.329 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     0.1569 ns |   2.4840 ns |  0.1362 ns |   0.005 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,539.4475 ns | 122.8708 ns |  6.7350 ns | 107.554 |    0.18 | 0.1678 |    2856 B |          NA |
| Cache_GetOrAdd_Direct          |    32.9085 ns |   0.3048 ns |  0.0167 ns |   1.000 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,870.6700 ns | 200.9405 ns | 11.0142 ns |  87.232 |    0.29 | 0.1297 |    2232 B |          NA |
| Send_Query_CacheHit            | 3,786.0051 ns | 134.5196 ns |  7.3735 ns | 115.047 |    0.20 | 0.1678 |    2832 B |          NA |
