```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.38GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.02 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    24.6888 ns |   3.4739 ns |  0.1904 ns |  0.82 |    0.02 |      - |         - |          NA |
| TypeCheck_Cached               |     9.2360 ns |   2.4040 ns |  0.1318 ns |  0.31 |    0.01 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9184 ns |   0.0359 ns |  0.0020 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 1,886.1541 ns | 192.7412 ns | 10.5648 ns | 62.66 |    1.48 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    30.1146 ns |  14.5619 ns |  0.7982 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,396.1687 ns |  99.9320 ns |  5.4776 ns | 46.38 |    1.08 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 1,870.6945 ns | 247.9439 ns | 13.5906 ns | 62.15 |    1.49 | 0.1583 |    2680 B |          NA |
