```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error         | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|--------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    25.6012 ns |     2.4553 ns |  0.1346 ns |  0.84 |    0.02 |      - |         - |          NA |
| TypeCheck_Cached               |     9.5026 ns |     0.9121 ns |  0.0500 ns |  0.31 |    0.01 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9518 ns |     0.0365 ns |  0.0020 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 1,892.4494 ns |   755.4657 ns | 41.4096 ns | 61.87 |    1.85 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    30.6001 ns |    15.0476 ns |  0.8248 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,397.1049 ns | 1,040.9422 ns | 57.0576 ns | 45.68 |    1.93 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 1,856.8342 ns |   594.0425 ns | 32.5615 ns | 60.71 |    1.68 | 0.1583 |    2680 B |          NA |
