```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.97 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    33.267 ns |   3.0389 ns |  0.1666 ns |  0.80 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    11.562 ns |   0.8270 ns |  0.0453 ns |  0.28 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.133 ns |   0.1570 ns |  0.0086 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,569.128 ns | 262.4576 ns | 14.3862 ns | 61.47 |    0.33 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    41.795 ns |   2.1487 ns |  0.1178 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,891.524 ns | 134.0630 ns |  7.3484 ns | 45.26 |    0.19 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,657.807 ns | 232.2776 ns | 12.7319 ns | 63.59 |    0.31 | 0.1564 |    2680 B |          NA |
