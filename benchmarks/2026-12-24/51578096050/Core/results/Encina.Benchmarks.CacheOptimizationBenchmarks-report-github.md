```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.39GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error         | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|--------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    38.478 ns |     3.0304 ns |  0.1661 ns |  0.86 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    12.349 ns |     0.2787 ns |  0.0153 ns |  0.28 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.200 ns |     0.2672 ns |  0.0146 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,609.014 ns |   250.4351 ns | 13.7272 ns | 58.35 |    0.69 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    44.720 ns |    10.1761 ns |  0.5578 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,991.764 ns |   222.1039 ns | 12.1743 ns | 44.54 |    0.54 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,789.433 ns | 1,006.8200 ns | 55.1872 ns | 62.38 |    1.26 | 0.1564 |    2680 B |          NA |
