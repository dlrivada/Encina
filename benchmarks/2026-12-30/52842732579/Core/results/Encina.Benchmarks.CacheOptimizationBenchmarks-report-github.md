```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    30.891 ns |   4.6799 ns |  0.2565 ns |  0.80 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    11.577 ns |   1.8775 ns |  0.1029 ns |  0.30 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.141 ns |   0.0394 ns |  0.0022 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,224.400 ns | 269.6687 ns | 14.7815 ns | 57.58 |    0.70 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    38.636 ns |   8.7070 ns |  0.4773 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,721.701 ns |  59.1108 ns |  3.2401 ns | 44.57 |    0.48 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,260.518 ns | 322.4606 ns | 17.6752 ns | 58.51 |    0.74 | 0.1564 |    2680 B |          NA |
