```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error         | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|--------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    25.3868 ns |     4.5157 ns |  0.2475 ns |  0.80 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |     9.0681 ns |     0.4456 ns |  0.0244 ns |  0.29 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9064 ns |     0.0480 ns |  0.0026 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 1,857.2737 ns |    63.4352 ns |  3.4771 ns | 58.71 |    0.48 | 0.1659 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    31.6372 ns |     5.3631 ns |  0.2940 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,391.0211 ns | 1,097.2882 ns | 60.1461 ns | 43.97 |    1.68 | 0.1316 |    2224 B |          NA |
| Send_Query_CacheHit            | 1,990.7293 ns |    74.4700 ns |  4.0820 ns | 62.93 |    0.52 | 0.1640 |    2776 B |          NA |
