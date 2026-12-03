```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.33 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    34.294 ns |   1.1420 ns |  0.0626 ns |  0.79 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    11.782 ns |   0.1915 ns |  0.0105 ns |  0.27 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.143 ns |   0.0105 ns |  0.0006 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,732.297 ns | 351.8314 ns | 19.2851 ns | 62.79 |    0.50 | 0.1640 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    43.517 ns |   4.6773 ns |  0.2564 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,107.606 ns | 797.1858 ns | 43.6964 ns | 48.43 |    0.90 | 0.1297 |    2224 B |          NA |
| Send_Query_CacheHit            | 2,874.989 ns | 388.6602 ns | 21.3038 ns | 66.07 |    0.54 | 0.1640 |    2776 B |          NA |
