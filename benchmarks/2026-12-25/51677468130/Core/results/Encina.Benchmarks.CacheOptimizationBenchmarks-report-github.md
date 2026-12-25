```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.05GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                         | Mean         | Error      | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    26.963 ns |  0.2584 ns |  0.3622 ns |  0.82 |    0.02 |      - |         - |          NA |
| TypeCheck_Cached               |     9.924 ns |  0.1088 ns |  0.1594 ns |  0.30 |    0.01 |      - |         - |          NA |
| TypeCheck_Direct               |     1.002 ns |  0.0065 ns |  0.0095 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,048.341 ns | 24.9036 ns | 34.9114 ns | 62.38 |    1.58 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    32.850 ns |  0.4318 ns |  0.6329 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,481.405 ns | 15.3897 ns | 22.0715 ns | 45.11 |    1.08 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,065.443 ns | 14.5849 ns | 20.4460 ns | 62.90 |    1.34 | 0.1564 |    2680 B |          NA |
