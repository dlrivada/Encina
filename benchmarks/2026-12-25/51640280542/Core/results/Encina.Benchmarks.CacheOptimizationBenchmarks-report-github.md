```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    42.740 ns |   4.4567 ns |  0.2443 ns |  0.84 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    16.652 ns |   4.1164 ns |  0.2256 ns |  0.33 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.298 ns |   0.2144 ns |  0.0118 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,519.205 ns | 187.8731 ns | 10.2980 ns | 49.35 |    0.18 | 0.0305 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    51.052 ns |   0.9383 ns |  0.0514 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,997.586 ns | 262.4963 ns | 14.3883 ns | 39.13 |    0.25 | 0.0229 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,648.883 ns | 141.0739 ns |  7.7327 ns | 51.89 |    0.14 | 0.0305 |    2680 B |          NA |
