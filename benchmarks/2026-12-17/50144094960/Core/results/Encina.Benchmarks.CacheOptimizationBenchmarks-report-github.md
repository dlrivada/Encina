```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.29 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    42.212 ns |   2.2488 ns |  0.1233 ns |  0.84 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    15.325 ns |   0.2762 ns |  0.0151 ns |  0.31 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.306 ns |   0.1283 ns |  0.0070 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,534.358 ns | 273.5115 ns | 14.9921 ns | 70.64 |    0.35 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    50.035 ns |   3.5706 ns |  0.1957 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,697.866 ns | 257.8948 ns | 14.1361 ns | 53.92 |    0.31 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 3,715.457 ns | 488.0188 ns | 26.7500 ns | 74.26 |    0.53 | 0.1564 |    2680 B |          NA |
