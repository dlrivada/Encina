```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    33.836 ns |   9.0667 ns |  0.4970 ns |  0.79 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    11.532 ns |   0.3685 ns |  0.0202 ns |  0.27 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.125 ns |   0.0034 ns |  0.0002 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,580.760 ns | 190.3044 ns | 10.4312 ns | 60.05 |    0.47 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    42.979 ns |   6.2808 ns |  0.3443 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,050.905 ns | 147.3806 ns |  8.0784 ns | 47.72 |    0.37 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,757.081 ns | 342.6899 ns | 18.7840 ns | 64.15 |    0.59 | 0.1564 |    2680 B |          NA |
