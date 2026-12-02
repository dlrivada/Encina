```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    41.866 ns |   0.6138 ns | 0.0336 ns |  0.84 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    13.730 ns |   0.2592 ns | 0.0142 ns |  0.27 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     2.045 ns |   1.9214 ns | 0.1053 ns |  0.04 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,889.189 ns |  49.4127 ns | 2.7085 ns | 77.87 |    0.18 | 0.1068 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    49.944 ns |   2.3304 ns | 0.1277 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,804.707 ns | 131.0892 ns | 7.1854 ns | 56.16 |    0.18 | 0.0877 |    2224 B |          NA |
| Send_Query_CacheHit            | 3,972.960 ns |  72.1465 ns | 3.9546 ns | 79.55 |    0.19 | 0.1068 |    2776 B |          NA |
