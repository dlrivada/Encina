```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error         | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|--------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    24.7078 ns |     2.5082 ns |  0.1375 ns |  0.81 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |     9.3154 ns |     2.9623 ns |  0.1624 ns |  0.31 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9400 ns |     0.3164 ns |  0.0173 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 1,725.7740 ns |   122.4542 ns |  6.7121 ns | 56.53 |    0.22 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    30.5292 ns |     1.1753 ns |  0.0644 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,376.2660 ns | 1,052.6297 ns | 57.6982 ns | 45.08 |    1.64 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 1,775.8067 ns |   555.4495 ns | 30.4461 ns | 58.17 |    0.87 | 0.1583 |    2680 B |          NA |
