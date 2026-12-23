```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    26.6091 ns |   1.6679 ns |  0.0914 ns |  0.82 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |     9.9993 ns |   3.1322 ns |  0.1717 ns |  0.31 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9795 ns |   0.0718 ns |  0.0039 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 1,881.0406 ns | 338.4780 ns | 18.5531 ns | 58.17 |    0.62 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    32.3366 ns |   4.3058 ns |  0.2360 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,427.7580 ns |  95.6780 ns |  5.2444 ns | 44.15 |    0.31 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 1,924.6586 ns | 239.7554 ns | 13.1418 ns | 59.52 |    0.51 | 0.1564 |    2680 B |          NA |
