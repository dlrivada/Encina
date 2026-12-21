```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    41.154 ns |   0.6096 ns |  0.0334 ns |  0.80 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    15.358 ns |   1.1853 ns |  0.0650 ns |  0.30 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.308 ns |   0.1154 ns |  0.0063 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,552.532 ns |  38.5861 ns |  2.1150 ns | 69.19 |    0.28 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    51.343 ns |   4.4259 ns |  0.2426 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,680.779 ns | 311.0735 ns | 17.0510 ns | 52.21 |    0.36 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 3,628.306 ns | 384.7699 ns | 21.0905 ns | 70.67 |    0.46 | 0.1564 |    2680 B |          NA |
