```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.14GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.67 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    41.667 ns |   6.4394 ns |  0.3530 ns |  0.82 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    15.327 ns |   0.3453 ns |  0.0189 ns |  0.30 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.303 ns |   0.0162 ns |  0.0009 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,510.785 ns | 286.4099 ns | 15.6991 ns | 69.45 |    0.28 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    50.553 ns |   1.0389 ns |  0.0569 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,724.619 ns | 185.9836 ns | 10.1944 ns | 53.90 |    0.18 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 3,669.786 ns | 199.4663 ns | 10.9334 ns | 72.59 |    0.20 | 0.1564 |    2680 B |          NA |
