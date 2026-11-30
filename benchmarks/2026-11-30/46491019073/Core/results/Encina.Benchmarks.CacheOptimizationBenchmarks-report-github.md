```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.36GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.41 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    23.8005 ns |   3.7724 ns |  0.2068 ns |  0.94 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |     8.8748 ns |   1.4030 ns |  0.0769 ns |  0.35 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     0.8980 ns |   0.0275 ns |  0.0015 ns |  0.04 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,398.0719 ns |  61.5574 ns |  3.3742 ns | 95.18 |    0.99 | 0.1678 |    2856 B |          NA |
| Cache_GetOrAdd_Direct          |    25.1963 ns |   5.4667 ns |  0.2996 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,942.7800 ns | 226.1375 ns | 12.3954 ns | 77.11 |    0.90 | 0.1297 |    2232 B |          NA |
| Send_Query_CacheHit            | 2,514.6745 ns | 214.0782 ns | 11.7343 ns | 99.81 |    1.11 | 0.1678 |    2832 B |          NA |
