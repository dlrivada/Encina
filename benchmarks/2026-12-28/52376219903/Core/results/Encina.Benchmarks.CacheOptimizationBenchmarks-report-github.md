```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.47 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    26.2576 ns |   3.7433 ns |  0.2052 ns |  0.81 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |     9.6077 ns |   2.1596 ns |  0.1184 ns |  0.30 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9594 ns |   0.0440 ns |  0.0024 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 1,897.1447 ns | 948.3604 ns | 51.9828 ns | 58.85 |    1.44 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    32.2381 ns |   4.0964 ns |  0.2245 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,450.2027 ns | 443.0341 ns | 24.2842 ns | 44.99 |    0.71 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 1,935.5816 ns | 641.5008 ns | 35.1628 ns | 60.04 |    1.01 | 0.1564 |    2680 B |          NA |
