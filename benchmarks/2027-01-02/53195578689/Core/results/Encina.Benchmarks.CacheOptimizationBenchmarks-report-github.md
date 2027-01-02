```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    24.7892 ns |   9.1212 ns |  0.5000 ns |  0.81 |    0.02 |      - |         - |          NA |
| TypeCheck_Cached               |     8.9931 ns |   1.9023 ns |  0.1043 ns |  0.29 |    0.01 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9180 ns |   0.0303 ns |  0.0017 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 1,758.0564 ns | 262.1185 ns | 14.3676 ns | 57.23 |    0.93 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    30.7266 ns |   9.3820 ns |  0.5143 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,273.6253 ns | 173.5882 ns |  9.5150 ns | 41.46 |    0.66 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 1,768.6189 ns |  85.9443 ns |  4.7109 ns | 57.57 |    0.85 | 0.1583 |    2680 B |          NA |
