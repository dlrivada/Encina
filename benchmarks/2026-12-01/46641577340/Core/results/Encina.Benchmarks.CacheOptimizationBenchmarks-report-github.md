```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.32 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    27.5701 ns |   4.5848 ns | 0.2513 ns |  0.82 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |     9.8366 ns |   2.0546 ns | 0.1126 ns |  0.29 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9818 ns |   0.1219 ns | 0.0067 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,137.0959 ns |  63.9365 ns | 3.5046 ns | 63.47 |    0.26 | 0.1640 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    33.6717 ns |   2.7639 ns | 0.1515 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,487.6344 ns | 111.6606 ns | 6.1205 ns | 44.18 |    0.23 | 0.1316 |    2224 B |          NA |
| Send_Query_CacheHit            | 2,255.9688 ns | 137.9345 ns | 7.5607 ns | 67.00 |    0.33 | 0.1640 |    2776 B |          NA |
