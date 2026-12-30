```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    33.908 ns |   6.0995 ns |  0.3343 ns |  0.80 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    11.693 ns |   3.0075 ns |  0.1648 ns |  0.28 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.126 ns |   0.0076 ns |  0.0004 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,580.429 ns | 468.1860 ns | 25.6629 ns | 61.14 |    0.65 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    42.204 ns |   5.4607 ns |  0.2993 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,039.963 ns |  92.6750 ns |  5.0798 ns | 48.34 |    0.32 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,792.879 ns | 302.5785 ns | 16.5853 ns | 66.18 |    0.53 | 0.1564 |    2680 B |          NA |
