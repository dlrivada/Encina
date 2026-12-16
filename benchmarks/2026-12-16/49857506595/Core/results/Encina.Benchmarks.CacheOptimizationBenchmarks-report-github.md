```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.63 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error         | StdDev      | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|--------------:|------------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    24.8117 ns |     1.2661 ns |   0.0694 ns |  0.82 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |     9.3844 ns |     6.5082 ns |   0.3567 ns |  0.31 |    0.01 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9352 ns |     0.3439 ns |   0.0189 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 1,990.6424 ns | 1,157.1906 ns |  63.4295 ns | 65.45 |    1.81 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    30.4139 ns |     1.4523 ns |   0.0796 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,410.1256 ns |   490.7577 ns |  26.9001 ns | 46.36 |    0.77 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,058.5687 ns | 1,833.6110 ns | 100.5064 ns | 67.69 |    2.87 | 0.1564 |    2680 B |          NA |
